import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom, Observable } from 'rxjs';
import { apiResource } from '../../core/api/api-resource';
import { IntermediariesApi } from '../../core/api/intermediaries.api';
import { IntermediaryOverview, IntermediaryStanding } from '../../core/api/models';
import { NotificationService } from '../../core/notifications/notification.service';
import { LoadError } from '../../shared/load-error/load-error';
import { AdminNav } from './admin-nav';

/** Administrators follow the intermediaries, set their allowance and suspend them. */
@Component({
  selector: 'ams-intermediaries',
  imports: [RouterLink, TranslatePipe, LoadError, AdminNav],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './intermediaries.html',
})
export class Intermediaries {
  private readonly api = inject(IntermediariesApi);
  private readonly notifications = inject(NotificationService);

  protected readonly busy = signal(false);
  /** The intermediary being managed (its panel is open). */
  protected readonly managed = signal<string | null>(null);
  protected readonly reason = signal('');

  protected readonly intermediaries = apiResource({ stream: () => this.api.all() });

  protected manage(userId: string | null): void {
    this.managed.set(userId);
    this.reason.set('');
  }

  protected suspend(i: IntermediaryOverview): Promise<void> {
    return this.run(this.api.suspend(i.userId, this.reason().trim()), 'suspend-done');
  }

  protected reinstate(i: IntermediaryOverview): Promise<void> {
    return this.run(this.api.reinstate(i.userId), 'reinstate-done');
  }

  /** An empty field means the progressive allowance. */
  protected setAllowance(i: IntermediaryOverview, value: string): Promise<void> {
    return this.run(
      this.api.setAllowance(i.userId, value.trim() ? Number(value) : null),
      'allowance-done',
    );
  }

  private async run(request: Observable<IntermediaryStanding>, message: string): Promise<void> {
    this.busy.set(true);
    try {
      await firstValueFrom(request);
      this.intermediaries.reload();
      this.notifications.success(`admin.intermediaries.${message}`);
      this.manage(null);
    } finally {
      this.busy.set(false);
    }
  }
}
