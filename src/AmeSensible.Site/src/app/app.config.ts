import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import {
  ApplicationConfig,
  inject,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
} from '@angular/core';
import { provideRouter, TitleStrategy, withComponentInputBinding, withInMemoryScrolling } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { provideTranslateHttpLoader } from '@ngx-translate/http-loader';

import { routes } from './app.routes';
import { authInterceptor } from './core/auth/auth.interceptor';
import { AuthService } from './core/auth/auth.service';
import { APP_CONFIG, AppConfig } from './core/config/app-config';
import { LanguageService } from './core/i18n/language.service';
import { errorInterceptor } from './core/notifications/error.interceptor';
import { SeoService } from './core/seo/seo.service';

export function createAppConfig(config: AppConfig): ApplicationConfig {
  return {
    providers: [
      { provide: APP_CONFIG, useValue: config },
      provideBrowserGlobalErrorListeners(),
      provideRouter(routes, withComponentInputBinding(), withInMemoryScrolling({ scrollPositionRestoration: 'top' })),
      { provide: TitleStrategy, useExisting: SeoService },
      provideHttpClient(withFetch(), withInterceptors([authInterceptor, errorInterceptor])),
      provideTranslateService({
        loader: provideTranslateHttpLoader({ prefix: '/i18n/', suffix: '.json', useHttpBackend: true }),
        fallbackLang: 'fr',
      }),
      provideAppInitializer(() => {
        inject(AuthService).start();
        return inject(LanguageService).init();
      }),
    ],
  };
}
