import {
  afterNextRender,
  Component,
  ElementRef,
  inject,
  Injector,
  signal,
  viewChild,
  ChangeDetectionStrategy,
} from '@angular/core';
import { FormArray, FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { HELP_CATEGORIES, HelpCategory, SoulInNeed } from '../../../core/api/models';
import { SoulsInNeedApi } from '../../../core/api/souls-in-need.api';
import { Position } from '../../../core/geo/geolocation.service';
import { Icon } from '../../../shared/icon/icon';
import { PositionPicker } from '../../../shared/position-picker/position-picker';

type NeedForm = FormGroup<{
  category: FormControl<HelpCategory>;
  description: FormControl<string>;
  isUrgent: FormControl<boolean>;
}>;

type Step = 1 | 2 | 3;

/** A Sensitive Soul reports a Soul In Need met in the street: where, which needs, how to recognise them. */
@Component({
  selector: 'ams-report-soul',
  imports: [ReactiveFormsModule, RouterLink, TranslatePipe, PositionPicker, Icon],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './report-soul.html',
  styleUrl: './report-soul.scss',
})
export class ReportSoul {
  private readonly api = inject(SoulsInNeedApi);
  private readonly injector = inject(Injector);
  private readonly heading = viewChild<ElementRef<HTMLElement>>('heading');

  protected readonly categories = HELP_CATEGORIES;
  protected readonly position = signal<Position | null>(null);
  protected readonly submitting = signal(false);
  protected readonly step = signal<Step>(1);
  /** The user tried to continue: what is missing is shown. */
  protected readonly attempted = signal(false);
  protected readonly created = signal<SoulInNeed | null>(null);
  /** Souls In Need already reported at this position: the user chooses before creating a new one. */
  protected readonly existing = signal<SoulInNeed[]>([]);

  protected readonly form = new FormGroup({
    description: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(280)],
    }),
    needs: new FormArray<NeedForm>([]),
  });

  protected next(): void {
    const complete = this.step() === 1 ? !!this.position() : this.form.controls.needs.length > 0;
    if (complete) {
      this.goTo(this.step() === 1 ? 2 : 3);
    } else {
      this.attempted.set(true);
    }
  }

  protected goTo(step: Step): void {
    this.attempted.set(false);
    this.step.set(step);
    this.showHeading();
  }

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
    const position = this.position();
    if (
      this.step() < 3 ||
      !position ||
      this.form.invalid ||
      this.form.controls.needs.length === 0
    ) {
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
        this.created.set(result.soulsInNeed[0]);
      } else {
        this.existing.set(result.soulsInNeed);
      }
      this.showHeading();
    } finally {
      this.submitting.set(false);
    }
  }

  /** The content changes without navigation: back to the top, and screen readers hear the new question. */
  private showHeading(): void {
    afterNextRender(
      () => {
        window.scrollTo({ top: 0 });
        this.heading()?.nativeElement.focus({ preventScroll: true });
      },
      { injector: this.injector },
    );
  }
}
