import { DOCUMENT, inject, Injectable, signal } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';

export const LANGUAGES = [
  { code: 'fr', label: 'Français' },
  { code: 'en', label: 'English' },
  { code: 'nl', label: 'Nederlands' },
  { code: 'de', label: 'Deutsch' },
] as const;

export type LanguageCode = (typeof LANGUAGES)[number]['code'];

const STORAGE_KEY = 'ams.lang';
const DEFAULT_LANGUAGE: LanguageCode = 'fr';

@Injectable({ providedIn: 'root' })
export class LanguageService {
  private readonly translate = inject(TranslateService);
  private readonly document = inject(DOCUMENT);

  readonly current = signal<LanguageCode>(DEFAULT_LANGUAGE);

  init(): Promise<unknown> {
    return this.use(this.preferred());
  }

  async use(code: LanguageCode): Promise<void> {
    await firstValueFrom(this.translate.use(code));
    this.current.set(code);
    this.document.documentElement.lang = code;
    localStorage.setItem(STORAGE_KEY, code);
  }

  private preferred(): LanguageCode {
    const candidates = [localStorage.getItem(STORAGE_KEY), ...navigator.languages.map((l) => l.slice(0, 2))];
    return (candidates.find((c) => LANGUAGES.some((l) => l.code === c)) as LanguageCode) ?? DEFAULT_LANGUAGE;
  }
}
