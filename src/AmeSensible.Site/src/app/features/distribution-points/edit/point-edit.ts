import { Component, inject, input, OnInit, signal, ChangeDetectionStrategy } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { DistributionPointsApi } from '../../../core/api/distribution-points.api';
import {
  DISTRIBUTION_POINT_TYPES,
  DistributionPointType,
  HELP_CATEGORIES,
  HelpCategory,
} from '../../../core/api/models';
import { Position } from '../../../core/geo/geolocation.service';
import { NotificationService } from '../../../core/notifications/notification.service';
import { PositionPicker } from '../../../shared/position-picker/position-picker';

/** An intermediary declares or updates a distribution point. */
@Component({
  selector: 'ams-point-edit',
  imports: [ReactiveFormsModule, RouterLink, TranslatePipe, PositionPicker],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './point-edit.html',
})
export class PointEdit implements OnInit {
  private readonly api = inject(DistributionPointsApi);
  private readonly router = inject(Router);
  private readonly notifications = inject(NotificationService);

  /** Route parameter; absent when declaring a new point. */
  readonly id = input<string>();

  protected readonly types = DISTRIBUTION_POINT_TYPES;
  protected readonly allCategories = HELP_CATEGORIES;
  protected readonly position = signal<Position | null>(null);
  protected readonly categories = signal<HelpCategory[]>([]);
  protected readonly submitted = signal(false);
  protected readonly submitting = signal(false);

  protected readonly form = new FormGroup({
    name: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(150)],
    }),
    type: new FormControl<DistributionPointType>('FoodBank', { nonNullable: true }),
    address: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(300)],
    }),
    openingHours: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(1000)],
    }),
    contact: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(200)] }),
    description: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(1000)],
    }),
  });

  async ngOnInit(): Promise<void> {
    const id = this.id();
    if (!id) {
      return;
    }
    const point = await firstValueFrom(this.api.get(Number(id)));
    this.form.patchValue({
      name: point.name,
      type: point.type,
      address: point.address,
      openingHours: point.openingHours ?? '',
      contact: point.contact ?? '',
      description: point.description ?? '',
    });
    this.position.set({ latitude: point.latitude, longitude: point.longitude });
    this.categories.set(point.categories);
  }

  protected toggle(category: HelpCategory): void {
    this.categories.update((list) =>
      list.includes(category) ? list.filter((c) => c !== category) : [...list, category],
    );
  }

  protected async submit(): Promise<void> {
    this.submitted.set(true);
    const position = this.position();
    if (this.form.invalid || !position || this.categories().length === 0) {
      return;
    }
    this.submitting.set(true);
    try {
      const value = this.form.getRawValue();
      const input = {
        ...value,
        ...position,
        categories: this.categories(),
        openingHours: value.openingHours || null,
        contact: value.contact || null,
        description: value.description || null,
      };
      const id = this.id();
      const point = await firstValueFrom(
        id ? this.api.update(Number(id), input) : this.api.create(input),
      );
      this.notifications.success('points.saved');
      await this.router.navigate(['/distribution-points', point.id]);
    } finally {
      this.submitting.set(false);
    }
  }
}
