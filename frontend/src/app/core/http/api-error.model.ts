/**
 * Mirrors the backend's single error shape exactly (plan.md §11, contracts/openapi.yaml
 * `Error` schema, research.md #9): RFC 9457 problem+json extended with errorCode and
 * correlationId. The Angular client relies on this shape being identical across every endpoint.
 */
export interface ApiError {
  type: string;
  title: string;
  status: number;
  detail: string;
  errorCode: string;
  correlationId: string;
}

export function isApiError(value: unknown): value is ApiError {
  return (
    typeof value === 'object' &&
    value !== null &&
    'errorCode' in value &&
    'correlationId' in value &&
    'status' in value
  );
}
