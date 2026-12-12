import { Component, inject, input, OnInit, signal, ChangeDetectionStrategy } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { DONATION_CATEGORIES, HelpCategory } from '../../../core/api/models';
import { OffersApi } from '../../../core/api/offers.api';
import { Position } from '../../../core/geo/geolocation.service';
import { NotificationService } from '../../../core/notifications/notification.service';
import { Icon } from '../../../shared/icon/icon';
import { PositionPicker } from '../../../shared/position-picker/position-picker';

/** A Sensitive Soul gives a surplus, an item or a skill. */
@Component({
  selector: 'ams-publish-offer',
  imports: [ReactiveFormsModule, RouterLink, TranslatePipe, PositionPicker, Icon],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './publish-offer.html',
})
export class PublishOffer implements OnInit {
  private readonly api = inject(OffersApi);
  private readonly router = inject(Router);
  private readonly notifications = inject(NotificationService);

  /** Query parameter: preselected category (e.g. Skill). */
  readonly category = input<string>();

  protected readonly categories = DONATION_CATEGORIES;
  protected readonly position = signal<Position | null>(null);
  protected readonly submitted = signal(false);
  protected readonly submitting = signal(false);

  protected readonly form = new FormGroup({
    category: new FormControl<HelpCategory | null>(null, Validators.required),
    title: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(120)],
    }),
    description: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(1000)],
    }),
  });

  ngOnInit(): void {
    const category = this.category();
    if (category && (DONATION_CATEGORIES as readonly string[]).includes(category)) {
      this.form.controls.category.setValue(category as HelpCategory);
    }
  }

  protected async submit(): Promise<void> {
    this.submitted.set(true);
    const position = this.position();
    if (this.form.invalid || !position) {
      return;
    }
    this.submitting.set(true);
    try {
      const value = this.form.getRawValue();
      const offer = await firstValueFrom(
        this.api.publish({
          category: value.category!,
          title: value.title,
          description: value.description || null,
          ...position,
        }),
      );
      this.notifications.success('offers.publish.done');
      await this.router.navigate(['/offers', offer.id]);
    } finally {
      this.submitting.set(false);
    }
  }
}
