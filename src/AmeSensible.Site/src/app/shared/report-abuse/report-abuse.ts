import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { AbuseReportsApi } from '../../core/api/abuse-reports.api';
import { ABUSE_REASONS, AbuseReason } from '../../core/api/models';
import { NotificationService } from '../../core/notifications/notification.service';

/** Reports an abuse about an offer or a distribution point to the administrators. */
@Component({
  selector: 'ams-report-abuse',
  imports: [TranslatePipe],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './report-abuse.html',
})
export class ReportAbuse {
  private readonly api = inject(AbuseReportsApi);
  private readonly notifications = inject(NotificationService);

  readonly offerId = input<number>();
  readonly distributionPointId = input<number>();

  protected readonly reasons = ABUSE_REASONS;
  protected readonly open = signal(false);
  protected readonly busy = signal(false);
  protected readonly reason = signal<AbuseReason>('Resale');
  protected readonly description = signal('');

  protected async submit(): Promise<void> {
    this.busy.set(true);
    try {
      await firstValueFrom(
        this.api.report({
          offerId: this.offerId(),
          distributionPointId: this.distributionPointId(),
          reason: this.reason(),
          description: this.description().trim(),
        }),
      );
      this.notifications.success('abuse.done');
      this.description.set('');
      this.open.set(false);
    } finally {
      this.busy.set(false);
    }
  }
}
