import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom, Observable } from 'rxjs';
import { apiResource } from '../../core/api/api-resource';
import { IntermediariesApi } from '../../core/api/intermediaries.api';
import { IntermediaryStanding } from '../../core/api/models';
import { NotificationService } from '../../core/notifications/notification.service';
import { LoadError } from '../../shared/load-error/load-error';
import { AdminNav } from './admin-nav';

/** Administrators follow the intermediaries, set their allowance and suspend them. */
@Component({
  selector: 'ams-intermediaries',
  imports: [TranslatePipe, LoadError, AdminNav],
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

  protected suspend(i: IntermediaryStanding): Promise<void> {
    return this.run(this.api.suspend(i.userId, this.reason().trim()), 'suspend-done');
  }

  protected reinstate(i: IntermediaryStanding): Promise<void> {
    return this.run(this.api.reinstate(i.userId), 'reinstate-done');
  }

  /** An empty field means the progressive allowance. */
  protected setAllowance(i: IntermediaryStanding, value: string): Promise<void> {
    return this.run(
      this.api.setAllowance(i.userId, value.trim() ? Number(value) : null),
      'allowance-done',
    );
  }

  private async run(request: Observable<IntermediaryStanding>, message: string): Promise<void> {
    this.busy.set(true);
    try {
      const updated = await firstValueFrom(request);
      this.intermediaries.set(
        (this.intermediaries.value() ?? []).map((i) => (i.userId === updated.userId ? updated : i)),
      );
      this.notifications.success(`admin.intermediaries.${message}`);
      this.manage(null);
    } finally {
      this.busy.set(false);
    }
  }
}
