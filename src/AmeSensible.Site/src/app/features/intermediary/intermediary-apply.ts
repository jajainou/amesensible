import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal, ChangeDetectionStrategy } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { apiResource } from '../../core/api/api-resource';
import { IntermediariesApi } from '../../core/api/intermediaries.api';
import { INTERMEDIARY_KINDS, IntermediaryKind } from '../../core/api/models';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { NotificationService } from '../../core/notifications/notification.service';
import { LoadError } from '../../shared/load-error/load-error';

/** A Sensitive Soul applies to become an intermediary (validated by an administrator). */
@Component({
  selector: 'ams-intermediary-apply',
  imports: [ReactiveFormsModule, RouterLink, TranslatePipe, DatePipe, LoadError],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './intermediary-apply.html',
})
export class IntermediaryApply {
  private readonly api = inject(IntermediariesApi);
  private readonly notifications = inject(NotificationService);
  protected readonly auth = inject(AuthService);
  protected readonly lang = inject(LanguageService).current;

  protected readonly kinds = INTERMEDIARY_KINDS;
  protected readonly submitted = signal(false);
  protected readonly submitting = signal(false);

  protected readonly applications = apiResource({ stream: () => this.api.mine() });
  protected readonly standing = apiResource({
    params: () => this.auth.isIntermediary() || undefined,
    stream: () => this.api.myStanding(),
  });
  protected readonly pending = computed(
    () => this.applications.value()?.some((a) => a.status === 'Pending') ?? false,
  );
  protected readonly approved = computed(
    () => this.applications.value()?.some((a) => a.status === 'Approved') ?? false,
  );

  protected readonly form = new FormGroup({
    kind: new FormControl<IntermediaryKind>('Association', { nonNullable: true }),
    organizationName: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(150)],
    }),
    motivation: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(2000)],
    }),
  });

  protected async submit(): Promise<void> {
    this.submitted.set(true);
    if (this.form.invalid) {
      return;
    }
    this.submitting.set(true);
    try {
      const { kind, organizationName, motivation } = this.form.getRawValue();
      await firstValueFrom(this.api.submit(kind, organizationName, motivation));
      this.notifications.success('intermediary.submitted');
      this.applications.reload();
    } finally {
      this.submitting.set(false);
    }
  }

  /** The role granted by the administrator is only in a new token. */
  protected async refreshAccess(): Promise<void> {
    await this.auth.refresh(true);
  }
}
