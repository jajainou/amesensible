import { Pipe, PipeTransform } from '@angular/core';

/** 350 → "350 m", 1240 → "1.2 km" (formatted for the given language). */
@Pipe({ name: 'distance' })
export class DistancePipe implements PipeTransform {
  transform(meters: number | null | undefined, lang = 'fr'): string {
    if (meters === null || meters === undefined) {
      return '';
    }
    if (meters < 1000) {
      return `${new Intl.NumberFormat(lang, { maximumFractionDigits: 0 }).format(Math.round(meters / 10) * 10)} m`;
    }
    return `${new Intl.NumberFormat(lang, { maximumFractionDigits: 1 }).format(meters / 1000)} km`;
  }
}
