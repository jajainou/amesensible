import { DatePipe } from '@angular/common';
import { Component, inject, signal, ChangeDetectionStrategy } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { apiResource } from '../../core/api/api-resource';
import { IntermediariesApi } from '../../core/api/intermediaries.api';
import { IntermediaryApplication, IntermediaryApplicationStatus } from '../../core/api/models';
import { LanguageService } from '../../core/i18n/language.service';
import { NotificationService } from '../../core/notifications/notification.service';
import { LoadError } from '../../shared/load-error/load-error';
import { RegistryUrlPipe } from '../../shared/pipes/registry-url.pipe';
import { AdminNav } from './admin-nav';

/** Administrators review the applications to become an intermediary. */
@Component({
  selector: 'ams-applications-review',
  imports: [TranslatePipe, DatePipe, LoadError, AdminNav, RegistryUrlPipe],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './applications-review.html',
})
export class ApplicationsReview {
  private readonly api = inject(IntermediariesApi);
  private readonly notifications = inject(NotificationService);
  protected readonly lang = inject(LanguageService).current;

  protected readonly statuses: IntermediaryApplicationStatus[] = [
    'Pending',
    'Approved',
    'Rejected',
  ];
  protected readonly status = signal<IntermediaryApplicationStatus>('Pending');
  protected readonly notes = signal<Record<number, string>>({});
  protected readonly busy = signal(false);

  protected readonly applications = apiResource({
    params: () => this.status(),
    stream: ({ params }) => this.api.list(params),
  });

  protected setNote(id: number, note: string): void {
    this.notes.update((notes) => ({ ...notes, [id]: note }));
  }

  protected async review(application: IntermediaryApplication, approve: boolean): Promise<void> {
    const note = this.notes()[application.id]?.trim() ?? '';
    if (!approve && !note) {
      this.notifications.error('admin.rejection-note-required');
      return;
    }
    this.busy.set(true);
    try {
      await firstValueFrom(
        approve
          ? this.api.approve(application.id, note || null)
          : this.api.reject(application.id, note),
      );
      this.notifications.success(approve ? 'admin.approved' : 'admin.rejected');
      this.applications.reload();
    } finally {
      this.busy.set(false);
    }
  }
}
