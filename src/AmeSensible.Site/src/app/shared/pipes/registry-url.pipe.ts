import { Pipe, PipeTransform } from '@angular/core';

/**
 * Page of the official register where an administrator checks a registration number (as normalized by the API).
 * Null when the number is not recognized or wrong: it has to be checked by hand.
 */
@Pipe({ name: 'registryUrl' })
export class RegistryUrlPipe implements PipeTransform {
  transform(number: string | null): string | null {
    if (!number) {
      return null;
    }
    // Belgium (BCE/KBO): the last two digits are 97 - (the first eight modulo 97).
    if (
      /^[01]\d{9}$/.test(number) &&
      97 - (Number(number.slice(0, 8)) % 97) === Number(number.slice(8))
    ) {
      return `https://kbopub.economie.fgov.be/kbopub/toonondernemingps.html?ondernemingsnummer=${number}`;
    }
    // France: SIREN (9 digits) or SIRET (14 digits, starting with the SIREN).
    if (/^(\d{9}|\d{14})$/.test(number) && luhn(number.slice(0, 9))) {
      return `https://annuaire-entreprises.data.gouv.fr/entreprise/${number.slice(0, 9)}`;
    }
    return null;
  }
}

function luhn(digits: string): boolean {
  const sum = [...digits].reverse().reduce((total, digit, index) => {
    const value = Number(digit) * (index % 2 ? 2 : 1);
    return total + (value > 9 ? value - 9 : value);
  }, 0);
  return sum % 10 === 0;
}
