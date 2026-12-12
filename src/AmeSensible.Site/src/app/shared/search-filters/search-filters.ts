import { Component, input, model, ChangeDetectionStrategy } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { HELP_CATEGORIES, HelpCategory } from '../../core/api/models';
import { Icon } from '../icon/icon';

export const SEARCH_RADII = [1000, 2000, 5000, 10000, 25000] as const;

/** Category and distance filters shared by the "nearby" pages. */
@Component({
  selector: 'ams-search-filters',
  imports: [TranslatePipe, Icon],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './search-filters.html',
})
export class SearchFilters {
  readonly category = model<HelpCategory | null>(null);
  readonly radius = model<number>(5000);

  readonly categories = input<readonly HelpCategory[]>(HELP_CATEGORIES);

  protected readonly radii = SEARCH_RADII;

  protected toggle(category: HelpCategory): void {
    this.category.update((current) => (current === category ? null : category));
  }
}
