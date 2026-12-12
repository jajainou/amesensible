import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal, ChangeDetectionStrategy } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom, Observable, of } from 'rxjs';
import { apiResource } from '../../core/api/api-resource';
import { DistributionPointsApi } from '../../core/api/distribution-points.api';
import { Need, Offer, SoulInNeed } from '../../core/api/models';
import { OffersApi } from '../../core/api/offers.api';
import { SoulsInNeedApi } from '../../core/api/souls-in-need.api';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { NotificationService } from '../../core/notifications/notification.service';
import { Icon } from '../../shared/icon/icon';
import { PluralPipe } from '../../shared/pipes/plural.pipe';
import { RelativeTimePipe } from '../../shared/pipes/relative-time.pipe';
import { LoadError } from '../../shared/load-error/load-error';

/** A need I took charge of, with the person who waits for it. */
interface Commitment {
  soul: SoulInNeed;
  need: Need;
}

/** What waits for me first, then what I reported, what I give, what I take charge of. */
@Component({
  selector: 'ams-my-activity',
  imports: [RouterLink, TranslatePipe, DatePipe, PluralPipe, RelativeTimePipe, Icon, LoadError],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './my-activity.html',
  styleUrl: './my-activity.scss',
})
export class MyActivity {
  protected readonly auth = inject(AuthService);
  protected readonly lang = inject(LanguageService).current;
  private readonly soulsApi = inject(SoulsInNeedApi);
  private readonly offersApi = inject(OffersApi);
  private readonly pointsApi = inject(DistributionPointsApi);

  private readonly notifications = inject(NotificationService);

  protected readonly busy = signal(false);
  protected readonly souls = apiResource({ stream: () => this.soulsApi.mine() });
  protected readonly offers = apiResource({ stream: () => this.offersApi.mine() });
  protected readonly points = apiResource({
    params: () => this.auth.isIntermediary(),
    stream: ({ params }) => (params ? this.pointsApi.mine() : of([])),
  });

  protected readonly loading = computed(() => !this.souls.value() || !this.offers.value());

  /** The closest deadline first. */
  protected readonly commitments = computed<Commitment[]>(() =>
    (this.souls.value() ?? [])
      .filter((soul) => soul.status === 'Active')
      .flatMap((soul) => soul.needs.map((need) => ({ soul, need })))
      .filter(({ need }) => need.status === 'TakenCharge' && need.takenChargeByMe)
      .sort(
        (a, b) =>
          Date.parse(a.need.takenChargeUntil ?? '') - Date.parse(b.need.takenChargeUntil ?? ''),
      ),
  );

  private readonly reserved = computed(() =>
    (this.offers.value() ?? []).filter((o) => o.status === 'Reserved'),
  );
  protected readonly toHandOver = computed(() => this.reserved().filter((o) => o.heldByMe));
  protected readonly toCollect = computed(() =>
    this.reserved().filter((o) => o.reservedByMe && !o.heldByMe),
  );

  protected readonly todoCount = computed(
    () => this.commitments().length + this.toHandOver().length + this.toCollect().length,
  );

  protected readonly fulfilledCount = computed(
    () =>
      (this.souls.value() ?? [])
        .flatMap((soul) => soul.needs)
        .filter((need) => need.status === 'Fulfilled' && need.takenChargeByMe).length,
  );

  protected needAction(
    { soul, need }: Commitment,
    action: 'fulfil' | 'take-charge' | 'release',
    message: 'fulfil' | 'extend' | 'release',
  ): Promise<void> {
    return this.run(
      this.soulsApi.needAction(soul.id, need.id, action),
      `souls.need.${message}-done`,
    );
  }

  protected handOver(offer: Offer): Promise<void> {
    return this.run(this.offersApi.act(offer.id, 'hand-over'), 'offers.hand-over-done');
  }

  private async run(request: Observable<unknown>, successKey: string): Promise<void> {
    this.busy.set(true);
    try {
      await firstValueFrom(request);
      this.notifications.success(successKey);
      this.souls.reload();
      this.offers.reload();
    } finally {
      this.busy.set(false);
    }
  }
}
