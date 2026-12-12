import { Pipe, PipeTransform } from '@angular/core';

/** Translation key for a count: 'x' → 'x.one' or 'x.other' (the four UI languages only need these two). */
@Pipe({ name: 'plural' })
export class PluralPipe implements PipeTransform {
  transform(key: string, count: number): string {
    return `${key}.${count === 1 ? 'one' : 'other'}`;
  }
}
