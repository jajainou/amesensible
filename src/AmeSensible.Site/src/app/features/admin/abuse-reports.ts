import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { AbuseReportsApi } from '../../core/api/abuse-reports.api';
import { apiResource } from '../../core/api/api-resource';
import { AbuseReport, AbuseReportStatus } from '../../core/api/models';
import { LanguageService } from '../../core/i18n/language.service';
import { NotificationService } from '../../core/notifications/notification.service';
import { LoadError } from '../../shared/load-error/load-error';
import { AdminNav } from './admin-nav';

/** Administrators examine the abuses reported by the members. */
@Component({
  selector: 'ams-abuse-reports',
  imports: [TranslatePipe, DatePipe, RouterLink, LoadError, AdminNav],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './abuse-reports.html',
})
export class AbuseReports {
  private readonly api = inject(AbuseReportsApi);
  private readonly notifications = inject(NotificationService);
  protected readonly lang = inject(LanguageService).current;

  protected readonly statuses: AbuseReportStatus[] = ['Pending', 'Upheld', 'Dismissed'];
  protected readonly status = signal<AbuseReportStatus>('Pending');
  protected readonly busy = signal(false);

  protected readonly reports = apiResource({
    params: () => this.status(),
    stream: ({ params }) => this.api.list(params),
  });

  protected async review(report: AbuseReport, upheld: boolean, note: string): Promise<void> {
    this.busy.set(true);
    try {
      await firstValueFrom(this.api.review(report.id, upheld, note.trim() || null));
      this.notifications.success('admin.reports.done');
      this.reports.reload();
    } finally {
      this.busy.set(false);
    }
  }
}
