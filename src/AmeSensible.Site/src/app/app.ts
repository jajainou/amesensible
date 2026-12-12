import {
  Component,
  ElementRef,
  inject,
  ChangeDetectionStrategy,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  NavigationStart,
  Router,
  RouterLink,
  RouterLinkActive,
  RouterOutlet,
} from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { filter } from 'rxjs';
import { AuthService } from './core/auth/auth.service';
import { LanguageCode, LANGUAGES, LanguageService } from './core/i18n/language.service';
import { Icon } from './shared/icon/icon';
import { Toasts } from './shared/toasts/toasts';

@Component({
  selector: 'ams-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, TranslatePipe, Icon, Toasts],
  templateUrl: './app.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './app.scss',
  host: {
    '(document:click)': 'closeMenuFromOutside($event)',
    '(document:keydown.escape)': 'menuOpen.set(false)',
  },
})
export class App {
  protected readonly auth = inject(AuthService);
  protected readonly language = inject(LanguageService);
  protected readonly languages = LANGUAGES;

  /** Small screens only: language and account are always visible on large ones. */
  protected readonly menuOpen = signal(false);
  private readonly router = inject(Router);
  private readonly header = viewChild.required<ElementRef<HTMLElement>>('header');

  constructor() {
    this.router.events
      .pipe(
        filter((event) => event instanceof NavigationStart),
        takeUntilDestroyed(),
      )
      .subscribe(() => this.menuOpen.set(false));
  }

  protected closeMenuFromOutside(event: Event): void {
    if (!this.header().nativeElement.contains(event.target as Node)) {
      this.menuOpen.set(false);
    }
  }

  protected async changeLanguage(code: string): Promise<void> {
    await this.language.use(code as LanguageCode);
    // The choice replaces the language asked by the address, which would win at the next load.
    if (this.router.parseUrl(this.router.url).queryParamMap.has('lang')) {
      await this.router.navigate([], {
        queryParams: { lang: null },
        queryParamsHandling: 'merge',
        replaceUrl: true,
      });
    }
  }

  protected login(): void {
    void this.auth.login(undefined, this.language.current());
  }

  protected register(): void {
    void this.auth.register(this.language.current());
  }
}
