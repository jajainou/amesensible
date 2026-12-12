import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { HelpCategory } from '../../core/api/models';

type CategoryIcons = Record<HelpCategory, string>;

/** Outlines on a 24 × 24 grid. The kinds of help have the name of their category. */
const CATEGORY_ICONS: CategoryIcons = {
  Food: 'M3 11h18a9 9 0 0 1-18 0zM8 7c0-2 2-2 2-4M13 7c0-2 2-2 2-4',
  Clothing: 'M8 4l-5 3 2 4 2-1v10h10V10l2 1 2-4-5-3a4 4 0 0 1-8 0z',
  Hygiene: 'M12 3c4 5 6 8 6 11a6 6 0 0 1-12 0c0-3 2-6 6-11z',
  Book: 'M4 5c3-1 6-1 8 1 2-2 5-2 8-1v13c-3-1-6-1-8 1-2-2-5-2-8-1zM12 6v13',
  Medicine: 'M9 3h6v6h6v6h-6v6H9v-6H3V9h6z',
  Blanket: 'M4 5h16v14H4zM4 9h16M4 15h16M9 5v14M15 5v14',
  Shelter: 'M3 11l9-7 9 7M6 9v11h12V9M10 20v-6h4v6',
  Skill: 'M14 6a4 4 0 0 1 5-3l-2.5 2.5 2 2L21 5a4 4 0 0 1-5 5l-8 9a2 2 0 0 1-3-3l9-8z',
  Other:
    'M4 12a1 1 0 1 0 2 0a1 1 0 1 0-2 0M11 12a1 1 0 1 0 2 0a1 1 0 1 0-2 0M18 12a1 1 0 1 0 2 0a1 1 0 1 0-2 0',
};

const ICONS = {
  ...CATEGORY_ICONS,
  heart: 'M12 20S4 15 4 9a4 4 0 0 1 8-1 4 4 0 0 1 8 1c0 6-8 11-8 11z',
  gift: 'M4 10h16v10H4zM3 6h18v4H3zM12 6v14M12 6C9 6 7 5 7 3.5s4-1.5 5 2.5c1-4 5-4 5-2.5S15 6 12 6z',
  pin: 'M12 21s7-6 7-12a7 7 0 0 0-14 0c0 6 7 12 7 12zM12 11.5a2.5 2.5 0 1 0 0-5 2.5 2.5 0 0 0 0 5z',
  list: 'M4 6h16M4 12h16M4 18h10',
  check: 'M5 12l5 5 9-10',
  next: 'M9 5l7 7-7 7',
  back: 'M15 5l-7 7 7 7',
  lock: 'M6 11h12v9H6zM8 11V8a4 4 0 0 1 8 0v3',
  map: 'M3 6l6-2 6 2 6-2v14l-6 2-6-2-6 2zM9 4v14M15 6v14',
  clock: 'M12 21a9 9 0 1 0 0-18 9 9 0 0 0 0 18zM12 7v5l3 2',
  phone: 'M6 3h4l1 5-3 2a12 12 0 0 0 6 6l2-3 5 1v4a2 2 0 0 1-2 2A17 17 0 0 1 4 5a2 2 0 0 1 2-2z',
};

export type IconName = keyof typeof ICONS;

/** Decorative: always written next to a text that says the same. */
@Component({
  selector: 'ams-icon',
  templateUrl: './icon.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './icon.scss',
})
export class Icon {
  readonly name = input.required<IconName>();
  protected readonly path = computed(() => ICONS[this.name()]);
}
