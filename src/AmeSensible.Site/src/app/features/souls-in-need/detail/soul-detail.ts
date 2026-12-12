import { DatePipe } from '@angular/common';
import { Component, computed, inject, input, signal, ChangeDetectionStrategy } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom, Observable } from 'rxjs';
import { HELP_CATEGORIES, HelpCategory, Need, Offer, SoulInNeed } from '../../../core/api/models';
import { apiResource } from '../../../core/api/api-resource';
import { OffersApi } from '../../../core/api/offers.api';
import { SoulsInNeedApi } from '../../../core/api/souls-in-need.api';
import { AuthService } from '../../../core/auth/auth.service';
import { Position } from '../../../core/geo/geolocation.service';
import { LanguageService } from '../../../core/i18n/language.service';
import { NotificationService } from '../../../core/notifications/notification.service';
import { Icon } from '../../../shared/icon/icon';
import { MapMarker, MapView } from '../../../shared/map/map-view';
import { DistancePipe } from '../../../shared/pipes/distance.pipe';
import { RelativeTimePipe } from '../../../shared/pipes/relative-time.pipe';
import { PositionPicker } from '../../../shared/position-picker/position-picker';
import { LoadError } from '../../../shared/load-error/load-error';

@Component({
  selector: 'ams-soul-detail',
  imports: [
    RouterLink,
    TranslatePipe,
    DatePipe,
    MapView,
    DistancePipe,
    RelativeTimePipe,
    PositionPicker,
    Icon,
    LoadError,
  ],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './soul-detail.html',
})
export class SoulDetail {
  private readonly api = inject(SoulsInNeedApi);
  private readonly offersApi = inject(OffersApi);
  private readonly notifications = inject(NotificationService);
  protected readonly auth = inject(AuthService);
  protected readonly lang = inject(LanguageService).current;

  /** Route parameter. */
  readonly id = input.required<string>();

  protected readonly categories = HELP_CATEGORIES;
  protected readonly busy = signal(false);
  protected readonly newNeed = signal<HelpCategory | null>(null);
  protected readonly newNeedUrgent = signal(false);
  /** New position being chosen when the person moved (null = not moving). */
  protected readonly newPosition = signal<Position | null>(null);
  protected readonly moving = signal(false);
  /** Need whose matching offers are displayed. */
  protected readonly matchingFor = signal<number | null>(null);

  protected readonly soul = apiResource({
    params: () => Number(this.id()),
    stream: ({ params }) => this.api.get(params),
  });

  protected readonly matchingOffers = apiResource({
    params: () => {
      const needId = this.matchingFor();
      return needId ? { soulId: Number(this.id()), needId } : undefined;
    },
    stream: ({ params }) => this.api.matchingOffers(params.soulId, params.needId, 10000),
  });

  protected readonly markers = computed<MapMarker[]>(() => {
    const soul = this.soul.value();
    return soul
      ? [
          {
            id: soul.id,
            kind: 'soul',
            latitude: soul.latitude,
            longitude: soul.longitude,
            label: '',
          },
        ]
      : [];
  });

  /** "Someone takes care of it": done once no need waits for a helper any more. */
  protected readonly progress = computed<'current' | 'done'>(() =>
    this.soul.value()?.needs.some((n) => n.status === 'Open') ? 'current' : 'done',
  );

  protected readonly canModerate = computed(
    () => !!this.soul.value()?.reportedByMe || this.auth.isAdmin(),
  );

  /** Those who know where the person is (reporter, helpers) or a moderator can move the report. */
  protected readonly canMove = computed(
    () => !!this.soul.value()?.isExactPosition || this.auth.isAdmin(),
  );

  protected isPending(need: Need): boolean {
    return need.status === 'Open' || need.status === 'TakenCharge';
  }

  protected needAction(
    need: Need,
    action: 'take-charge' | 'release' | 'fulfil' | 'cancel',
  ): Promise<void> {
    return this.run(
      this.api.needAction(Number(this.id()), need.id, action),
      `souls.need.${action}-done`,
    );
  }

  /** Taking charge again extends the commitment. */
  protected extend(need: Need): Promise<void> {
    return this.run(
      this.api.needAction(Number(this.id()), need.id, 'take-charge'),
      'souls.need.extend-done',
    );
  }

  protected reportAbsence(): Promise<void> {
    return this.run(this.api.reportAbsence(Number(this.id())), 'souls.detail.absence-done');
  }

  protected startMoving(): void {
    this.newPosition.set(null);
    this.moving.set(true);
  }

  protected async move(): Promise<void> {
    const position = this.newPosition();
    if (!position) {
      return;
    }
    await this.run(this.api.move(Number(this.id()), position), 'souls.detail.move-done');
    this.moving.set(false);
  }

  protected confirmPresence(): Promise<void> {
    return this.run(this.api.confirmPresence(Number(this.id())), 'souls.detail.confirm-done');
  }

  protected close(): Promise<void> {
    return this.run(this.api.close(Number(this.id())), 'souls.detail.close-done');
  }

  protected addNeed(): Promise<void> {
    const category = this.newNeed();
    if (!category) {
      return Promise.resolve();
    }
    const isUrgent = this.newNeedUrgent();
    this.newNeed.set(null);
    this.newNeedUrgent.set(false);
    return this.run(
      this.api.addNeed(Number(this.id()), { category, description: null, isUrgent }),
      'souls.detail.add-need-done',
    );
  }

  protected async give(offer: Offer, need: Need): Promise<void> {
    this.busy.set(true);
    try {
      await firstValueFrom(this.offersApi.distribute(offer.id, Number(this.id()), need.id));
      this.notifications.success('offers.distribute-done');
      this.matchingFor.set(null);
      this.soul.reload();
    } finally {
      this.busy.set(false);
    }
  }

  private async run(request: Observable<SoulInNeed>, successKey: string): Promise<void> {
    this.busy.set(true);
    try {
      this.soul.set(await firstValueFrom(request));
      this.notifications.success(successKey);
    } finally {
      this.busy.set(false);
    }
  }
}
