import { Pipe, PipeTransform } from '@angular/core';

const MINUTE = 60_000;
const HOUR = 60 * MINUTE;
const DAY = 24 * HOUR;

/** "il y a 2 heures", "dans 3 jours"… Rounded down, so that a deadline is never announced later than it is. */
@Pipe({ name: 'relativeTime' })
export class RelativeTimePipe implements PipeTransform {
  transform(date: string | null | undefined, lang = 'fr', now = Date.now()): string {
    if (!date) {
      return '';
    }
    const elapsed = new Date(date).getTime() - now;
    const size = Math.abs(elapsed);
    const [unit, length] =
      size >= DAY
        ? (['day', DAY] as const)
        : size >= HOUR
          ? (['hour', HOUR] as const)
          : (['minute', MINUTE] as const);
    return new Intl.RelativeTimeFormat(lang, { numeric: 'always' }).format(
      Math.trunc(elapsed / length),
      unit,
    );
  }
}
