import { Component, inject, ChangeDetectionStrategy } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { AuthService } from './core/auth/auth.service';
import { LanguageCode, LANGUAGES, LanguageService } from './core/i18n/language.service';
import { Toasts } from './shared/toasts/toasts';

@Component({
  selector: 'ams-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, TranslatePipe, Toasts],
  templateUrl: './app.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './app.scss',
})
export class App {
  protected readonly auth = inject(AuthService);
  protected readonly language = inject(LanguageService);
  protected readonly languages = LANGUAGES;

  protected changeLanguage(code: string): void {
    void this.language.use(code as LanguageCode);
  }

  protected login(): void {
    void this.auth.login(undefined, this.language.current());
  }

  protected register(): void {
    void this.auth.register(this.language.current());
  }
}
