import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal, ChangeDetectionStrategy } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom, Observable, of } from 'rxjs';
import { AbuseReportsApi } from '../../core/api/abuse-reports.api';
import { apiResource } from '../../core/api/api-resource';
import { DistributionPointsApi } from '../../core/api/distribution-points.api';
import { IntermediariesApi } from '../../core/api/intermediaries.api';
import { IntermediaryAlert, Need, Offer, SoulInNeed } from '../../core/api/models';
import { OffersApi } from '../../core/api/offers.api';
import { SoulsInNeedApi } from '../../core/api/souls-in-need.api';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { NotificationService } from '../../core/notifications/notification.service';
import { Icon } from '../../shared/icon/icon';
import { PluralPipe } from '../../shared/pipes/plural.pipe';
import { RelativeTimePipe } from '../../shared/pipes/relative-time.pipe';
import { LoadError } from '../../shared/load-error/load-error';
import { isNewsOverdue, newsDate, newsKey } from '../offers/donation-news';

/**
 * The other alerts can last although there is nothing to do (an outreach patrol helps the people it reports),
 * and the pending abuse reports have their own task.
 */
const TASK_ALERTS: IntermediaryAlert[] = ['DormantStock', 'ManyLosses'];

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
  private readonly intermediariesApi = inject(IntermediariesApi);
  private readonly abuseReportsApi = inject(AbuseReportsApi);

  private readonly notifications = inject(NotificationService);

  protected readonly busy = signal(false);
  protected readonly souls = apiResource({ stream: () => this.soulsApi.mine() });
  protected readonly offers = apiResource({ stream: () => this.offersApi.mine() });
  protected readonly points = apiResource({
    params: () => this.auth.isIntermediary(),
    stream: ({ params }) => (params ? this.pointsApi.mine() : of([])),
  });

  // Nothing is sent by e-mail: this is where the administrators learn that something waits for them.
  private readonly applications = apiResource({
    params: () => this.auth.isAdmin() || undefined,
    stream: () => this.intermediariesApi.list('Pending'),
  });
  private readonly abuseReports = apiResource({
    params: () => this.auth.isAdmin() || undefined,
    stream: () => this.abuseReportsApi.list('Pending'),
  });
  private readonly intermediaries = apiResource({
    params: () => this.auth.isAdmin() || undefined,
    stream: () => this.intermediariesApi.all(),
  });
  protected readonly adminTasks = computed(() =>
    [
      {
        key: 'activity.admin.reports',
        link: '/admin/abuse-reports',
        count: this.abuseReports.value()?.length ?? 0,
      },
      {
        key: 'activity.admin.applications',
        link: '/admin/applications',
        count: this.applications.value()?.length ?? 0,
      },
      {
        key: 'activity.admin.intermediaries',
        link: '/admin/intermediaries',
        count:
          this.intermediaries
            .value()
            ?.filter((i) => !i.isSuspended && i.alerts.some((a) => TASK_ALERTS.includes(a)))
            .length ?? 0,
      },
    ].filter((task) => task.count),
  );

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

  /** Received long ago: the one who holds it must tell what became of it. */
  protected readonly newsExpected = computed(() =>
    (this.offers.value() ?? []).filter(
      (o) => o.heldByMe && o.status !== 'Reserved' && isNewsOverdue(o),
    ),
  );
  protected readonly newsKey = newsKey;
  protected readonly newsDate = newsDate;

  protected readonly todoCount = computed(
    () =>
      this.commitments().length +
      this.toHandOver().length +
      this.toCollect().length +
      this.newsExpected().length +
      this.adminTasks().length,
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
