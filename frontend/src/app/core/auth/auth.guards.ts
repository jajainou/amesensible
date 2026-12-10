import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { LanguageService } from '../i18n/language.service';
import { AuthService } from './auth.service';

/** Redirects to the IDP login page when anonymous. */
export const authGuard: CanActivateFn = async (_, state) => {
  const auth = inject(AuthService);
  const language = inject(LanguageService);
  const router = inject(Router);
  await auth.ready();
  if (auth.authenticated()) {
    return true;
  }
  if (auth.available()) {
    await auth.login(state.url, language.current());
    return false;
  }
  return router.createUrlTree(['/']);
};

export const intermediaryGuard: CanActivateFn = async () => {
  const auth = inject(AuthService);
  const router = inject(Router);
  await auth.ready();
  return auth.isIntermediary() || router.createUrlTree(['/intermediary']);
};

export const adminGuard: CanActivateFn = async () => {
  const auth = inject(AuthService);
  const router = inject(Router);
  await auth.ready();
  return auth.isAdmin() || router.createUrlTree(['/']);
};
