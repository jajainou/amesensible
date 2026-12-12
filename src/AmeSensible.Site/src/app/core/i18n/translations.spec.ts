import de from '../../../../public/i18n/de.json';
import en from '../../../../public/i18n/en.json';
import fr from '../../../../public/i18n/fr.json';
import nl from '../../../../public/i18n/nl.json';
import { LANGUAGES } from './language.service';

type Translations = { [key: string]: string | Translations };

function flatten(translations: Translations, prefix = ''): Map<string, string> {
  return new Map(
    Object.entries(translations).flatMap(([key, value]) =>
      typeof value === 'string'
        ? [[prefix + key, value] as const]
        : [...flatten(value, `${prefix}${key}.`)],
    ),
  );
}

/** The `{{params}}` used by a translation. */
function params(text: string): string[] {
  return [...text.matchAll(/{{\s*(\w+)\s*}}/g)].map((match) => match[1]).sort();
}

const files: Record<string, Map<string, string>> = {
  fr: flatten(fr),
  en: flatten(en),
  nl: flatten(nl),
  de: flatten(de),
};
const allKeys = [...new Set(Object.values(files).flatMap((file) => [...file.keys()]))];

describe('translations', () => {
  it('cover every language offered by the UI', () => {
    expect(Object.keys(files).sort()).toEqual(LANGUAGES.map((l) => l.code).sort());
  });

  describe.each(Object.entries(files))('%s', (_, file) => {
    it('has every key', () => {
      expect(allKeys.filter((key) => !file.has(key))).toEqual([]);
    });

    it('has no empty text', () => {
      expect([...file].filter(([, text]) => !text.trim()).map(([key]) => key)).toEqual([]);
    });

    it('uses the same parameters as French', () => {
      const different = [...file].filter(
        ([key, text]) =>
          files['fr'].has(key) && params(text).join() !== params(files['fr'].get(key)!).join(),
      );
      expect(different.map(([key]) => key)).toEqual([]);
    });
  });
});
