import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { catchError, throwError } from 'rxjs';
import { ApiError, isApiError } from '../http/api-error.model';

/**
 * Normalizes every failed request into a single client-side shape (plan.md §11, §13): if the
 * server returned the standard Error body, it is surfaced as-is (including errorCode and
 * correlationId); otherwise a synthetic ApiError is constructed so callers never have to
 * distinguish "the API returned a structured error" from "the request failed before reaching
 * the standard error shape" (e.g., a network failure).
 *
 * This interceptor only normalizes the error — routing an unexpected failure to the shared
 * error-page component (spec FR-022, SC-006) is wired in T067 (US7), once that component's
 * navigation target exists.
 */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  return next(req).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse) {
        const apiError: ApiError = isApiError(error.error)
          ? error.error
          : {
              type: 'about:blank',
              title: 'Request Failed',
              status: error.status,
              detail: 'An unexpected error occurred. Please try again.',
              errorCode: 'CLIENT_REQUEST_FAILED',
              correlationId: error.headers.get('X-Correlation-Id') ?? '',
            };

        return throwError(() => apiError);
      }

      return throwError(() => error);
    }),
  );
};
