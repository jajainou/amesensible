import { DatePipe } from '@angular/common';
import { Component, computed, inject, input, signal, ChangeDetectionStrategy } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom, Observable } from 'rxjs';
import { HELP_CATEGORIES, HelpCategory, Need, Offer, SoulInNeed } from '../../../core/api/models';
import { OffersApi } from '../../../core/api/offers.api';
import { SoulsInNeedApi } from '../../../core/api/souls-in-need.api';
import { AuthService } from '../../../core/auth/auth.service';
import { LanguageService } from '../../../core/i18n/language.service';
import { NotificationService } from '../../../core/notifications/notification.service';
import { MapMarker, MapView } from '../../../shared/map/map-view';
import { DistancePipe } from '../../../shared/pipes/distance.pipe';

@Component({
  selector: 'ams-soul-detail',
  imports: [RouterLink, TranslatePipe, DatePipe, MapView, DistancePipe],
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
  /** Need whose matching offers are displayed. */
  protected readonly matchingFor = signal<number | null>(null);

  protected readonly soul = rxResource({
    params: () => Number(this.id()),
    stream: ({ params }) => this.api.get(params),
  });

  protected readonly matchingOffers = rxResource({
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

  protected readonly canModerate = computed(
    () => !!this.soul.value()?.reportedByMe || this.auth.isAdmin(),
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
    this.newNeed.set(null);
    return this.run(
      this.api.addNeed(Number(this.id()), category, null),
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
