import { HttpInterceptorFn } from '@angular/common/http';

export const CORRELATION_ID_HEADER = 'X-Correlation-Id';

/**
 * Attaches a client-generated correlation id to every outgoing request (plan.md §12,
 * research.md #8). The backend's CorrelationIdMiddleware echoes this id back rather than
 * generating its own when present, so client-side and server-side logs for the same request
 * share one id end-to-end (spec FR-024).
 */
export const correlationIdInterceptor: HttpInterceptorFn = (req, next) => {
  return next(
    req.clone({
      setHeaders: { [CORRELATION_ID_HEADER]: crypto.randomUUID() },
    }),
  );
};
