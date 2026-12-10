import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { NotificationService } from './notification.service';

/**
 * Turns API errors into notifications. The API returns ProblemDetails with a stable `code`
 * translated under `errors.<code>`.
 */
export const errorInterceptor: HttpInterceptorFn = (request, next) => {
  const notifications = inject(NotificationService);
  return next(request).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse && request.url.startsWith('/api/')) {
        notifications.error(errorKey(error));
      }
      return throwError(() => error);
    }),
  );
};

function errorKey(error: HttpErrorResponse): string {
  const code = (error.error as { code?: string } | null)?.code;
  if (code) {
    return `errors.${code}`;
  }
  switch (error.status) {
    case 0:
      return 'errors.network';
    case 400:
      return 'errors.validation';
    case 401:
      return 'errors.auth.required';
    case 403:
      return 'errors.forbidden';
    case 404:
      return 'errors.not-found';
    case 429:
      return 'errors.too-many-requests';
    default:
      return 'errors.unexpected';
  }
}
