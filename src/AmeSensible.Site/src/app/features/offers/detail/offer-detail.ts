import { DatePipe } from '@angular/common';
import { Component, computed, inject, input, signal, ChangeDetectionStrategy } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom, Observable } from 'rxjs';
import { apiResource } from '../../../core/api/api-resource';
import { DistributionPointsApi } from '../../../core/api/distribution-points.api';
import {
  DistributionPoint,
  Need,
  Offer,
  OFFER_LOSS_REASONS,
  OfferLossReason,
  SoulInNeed,
} from '../../../core/api/models';
import { IntermediariesApi } from '../../../core/api/intermediaries.api';
import { OfferAction, OffersApi } from '../../../core/api/offers.api';
import { AuthService } from '../../../core/auth/auth.service';
import { GeolocationService, Position } from '../../../core/geo/geolocation.service';
import { LanguageService } from '../../../core/i18n/language.service';
import { NotificationService } from '../../../core/notifications/notification.service';
import { Charter } from '../../../shared/charter/charter';
import { MapMarker, MapView } from '../../../shared/map/map-view';
import { DistancePipe } from '../../../shared/pipes/distance.pipe';
import { PositionPicker } from '../../../shared/position-picker/position-picker';
import { LoadError } from '../../../shared/load-error/load-error';
import { isNewsOverdue, newsDate, newsKey } from '../donation-news';
import { RelativeTimePipe } from '../../../shared/pipes/relative-time.pipe';
import { ReportAbuse } from '../../../shared/report-abuse/report-abuse';

/**
 * An offer and its journey: AS → INT (→ INT) → AB.
 * The available actions depend on the status and on the role of the viewer.
 */
@Component({
  selector: 'ams-offer-detail',
  imports: [
    RouterLink,
    TranslatePipe,
    DatePipe,
    MapView,
    PositionPicker,
    DistancePipe,
    RelativeTimePipe,
    LoadError,
    ReportAbuse,
    Charter,
  ],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './offer-detail.html',
})
export class OfferDetail {
  private readonly api = inject(OffersApi);
  private readonly pointsApi = inject(DistributionPointsApi);
  private readonly intermediariesApi = inject(IntermediariesApi);
  private readonly notifications = inject(NotificationService);
  private readonly geolocation = inject(GeolocationService);
  protected readonly auth = inject(AuthService);
  protected readonly lang = inject(LanguageService).current;

  readonly id = input.required<string>();

  protected readonly busy = signal(false);
  protected readonly republishing = signal(false);
  protected readonly republishPosition = signal<Position | null>(null);
  /** Position around which the matching needs are searched (null = hidden). */
  protected readonly matchingAround = signal<Position | null>(null);

  protected readonly offer = apiResource({
    params: () => Number(this.id()),
    stream: ({ params }) => this.api.get(params),
  });

  protected readonly matchingNeeds = apiResource({
    params: () => {
      const around = this.matchingAround();
      return around ? { id: Number(this.id()), ...around, distanceInMeters: 10000 } : undefined;
    },
    stream: ({ params }) => this.api.matchingNeeds(params.id, params),
  });

  /** How the holder is telling what became of the offer (null = no panel open). */
  protected readonly ending = signal<'point' | 'lost' | null>(null);
  protected readonly lossReasons = OFFER_LOSS_REASONS;
  protected readonly lossReason = signal<OfferLossReason>('Expired');
  protected readonly lossNote = signal('');

  protected readonly points = apiResource({
    params: () => this.ending() === 'point' || undefined,
    stream: () => this.pointsApi.mine(),
  });
  protected readonly suitablePoints = computed(() => {
    const category = this.offer.value()?.category;
    return (this.points.value() ?? []).filter(
      (p) => p.isActive && !!category && p.categories.includes(category),
    );
  });

  protected readonly markers = computed<MapMarker[]>(() => {
    const o = this.offer.value();
    return o?.latitude != null && o.longitude != null
      ? [{ id: o.id, kind: 'offer', latitude: o.latitude, longitude: o.longitude, label: o.title }]
      : [];
  });

  /** Names along the journey of the offer, from the donor to the current holder. */
  protected readonly journey = computed(() => {
    const o = this.offer.value();
    if (!o) {
      return [];
    }
    return o.handovers.length
      ? [o.handovers[0].from, ...o.handovers.map((h) => h.to)]
      : [o.holderName];
  });

  protected readonly canReserve = computed(() => {
    const o = this.offer.value();
    return !!o && o.status === 'Available' && !o.heldByMe && this.auth.isIntermediary();
  });

  protected readonly canDistribute = computed(() => {
    const o = this.offer.value();
    return !!o && o.heldByMe && (o.status === 'Available' || o.status === 'InStock');
  });

  /** Received from someone else: it cannot be withdrawn, its holder must tell what became of it. */
  protected readonly received = computed(() => !!this.offer.value()?.handovers.length);

  protected readonly newsKey = newsKey;
  protected readonly newsDate = newsDate;
  protected readonly newsOverdue = computed(() => {
    const o = this.offer.value();
    return !!o && isNewsOverdue(o);
  });

  /** There is someone else to report: the holder, who reserved the offer or who handed it over. */
  protected readonly canReport = computed(() => {
    const o = this.offer.value();
    return !!o && (!o.heldByMe || o.status === 'Reserved' || this.received());
  });

  protected async giveAtPoint(point: DistributionPoint): Promise<void> {
    await this.run(
      this.api.distributeAtPoint(Number(this.id()), point.id),
      'offers.give-at-point-done',
    );
    this.ending.set(null);
  }

  protected async declareLost(): Promise<void> {
    await this.run(
      this.api.declareLost(Number(this.id()), this.lossReason(), this.lossNote().trim() || null),
      'offers.declare-lost-done',
    );
    this.ending.set(null);
  }

  /** Shown before the first reservation of an intermediary who has not accepted the charter yet. */
  protected readonly charterOpen = signal(false);

  protected async reserve(): Promise<void> {
    this.busy.set(true);
    try {
      const standing = await firstValueFrom(this.intermediariesApi.myStanding());
      if (!standing.charterAcceptedAt && !standing.isSuspended) {
        this.charterOpen.set(true);
        return;
      }
    } finally {
      this.busy.set(false);
    }
    await this.act('reserve');
  }

  protected async acceptCharterAndReserve(): Promise<void> {
    this.busy.set(true);
    try {
      await firstValueFrom(this.intermediariesApi.acceptCharter());
      this.charterOpen.set(false);
    } finally {
      this.busy.set(false);
    }
    await this.act('reserve');
  }

  protected async handOver(event: Event, code: string): Promise<void> {
    event.preventDefault();
    if (code.trim()) {
      await this.run(this.api.handOver(Number(this.id()), code.trim()), 'offers.hand-over-done');
    }
  }

  protected act(action: OfferAction): Promise<void> {
    return this.run(this.api.act(Number(this.id()), action), `offers.${action}-done`);
  }

  protected async republish(): Promise<void> {
    const position = this.republishPosition();
    if (!position) {
      return;
    }
    await this.run(
      this.api.republish(Number(this.id()), position.latitude, position.longitude),
      'offers.republish-done',
    );
    this.republishing.set(false);
  }

  protected async findMatchingNeeds(): Promise<void> {
    this.matchingAround.set(await this.geolocation.locate());
  }

  protected async give(soul: SoulInNeed, need: Need): Promise<void> {
    await this.run(
      this.api.distribute(Number(this.id()), soul.id, need.id),
      'offers.distribute-done',
    );
    this.matchingAround.set(null);
  }

  private async run(request: Observable<Offer>, successKey: string): Promise<void> {
    this.busy.set(true);
    try {
      this.offer.set(await firstValueFrom(request));
      this.notifications.success(successKey);
    } finally {
      this.busy.set(false);
    }
  }
}
