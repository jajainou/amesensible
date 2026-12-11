import { Component, inject, signal, ChangeDetectionStrategy } from '@angular/core';
import { FormArray, FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { HELP_CATEGORIES, HelpCategory, SoulInNeed } from '../../../core/api/models';
import { SoulsInNeedApi } from '../../../core/api/souls-in-need.api';
import { Position } from '../../../core/geo/geolocation.service';
import { NotificationService } from '../../../core/notifications/notification.service';
import { PositionPicker } from '../../../shared/position-picker/position-picker';

type NeedForm = FormGroup<{
  category: FormControl<HelpCategory>;
  description: FormControl<string>;
  isUrgent: FormControl<boolean>;
}>;

/** A Sensitive Soul reports a Soul In Need met in the street, with its needs. */
@Component({
  selector: 'ams-report-soul',
  imports: [ReactiveFormsModule, RouterLink, TranslatePipe, PositionPicker],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './report-soul.html',
})
export class ReportSoul {
  private readonly api = inject(SoulsInNeedApi);
  private readonly router = inject(Router);
  private readonly notifications = inject(NotificationService);

  protected readonly categories = HELP_CATEGORIES;
  protected readonly position = signal<Position | null>(null);
  protected readonly submitting = signal(false);
  protected readonly submitted = signal(false);
  /** Souls In Need already reported at this position: the user chooses before creating a new one. */
  protected readonly existing = signal<SoulInNeed[]>([]);

  protected readonly form = new FormGroup({
    description: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(280)],
    }),
    needs: new FormArray<NeedForm>([]),
  });

  protected isSelected(category: HelpCategory): boolean {
    return this.form.controls.needs.controls.some((n) => n.controls.category.value === category);
  }

  protected toggle(category: HelpCategory): void {
    const needs = this.form.controls.needs;
    const index = needs.controls.findIndex((n) => n.controls.category.value === category);
    if (index >= 0) {
      needs.removeAt(index);
    } else {
      needs.push(
        new FormGroup({
          category: new FormControl(category, { nonNullable: true }),
          description: new FormControl('', {
            nonNullable: true,
            validators: [Validators.maxLength(500)],
          }),
          isUrgent: new FormControl(false, { nonNullable: true }),
        }),
      );
    }
  }

  protected async submit(confirmNew = false): Promise<void> {
    this.submitted.set(true);
    const position = this.position();
    if (!position || this.form.invalid || this.form.controls.needs.length === 0) {
      return;
    }
    this.submitting.set(true);
    try {
      const value = this.form.getRawValue();
      const result = await firstValueFrom(
        this.api.report({
          ...position,
          description: value.description || null,
          needs: value.needs.map((n) => ({
            category: n.category,
            description: n.description || null,
            isUrgent: n.isUrgent,
          })),
          confirmNew,
        }),
      );
      if (result.created) {
        this.notifications.success('souls.report.done');
        await this.router.navigate(['/souls-in-need', result.soulsInNeed[0].id]);
      } else {
        this.existing.set(result.soulsInNeed);
      }
    } finally {
      this.submitting.set(false);
    }
  }
}
