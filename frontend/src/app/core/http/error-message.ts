import { HttpErrorResponse } from '@angular/common/http';

/**
 * Turns an API error into a user-friendly message. The API returns RFC 7807
 * ProblemDetails, so "detail" (or the first validation error) is preferred.
 */
export function errorMessage(error: unknown, fallback = 'Something went wrong. Please try again.'): string {
  if (!(error instanceof HttpErrorResponse)) return fallback;
  if (error.status === 0) return 'Cannot reach the server. Is the API running?';

  const body = error.error as { detail?: string; title?: string; errors?: Record<string, string[]> } | null;
  if (body?.detail) return body.detail;

  const firstValidationError = body?.errors ? Object.values(body.errors).flat()[0] : undefined;
  return firstValidationError ?? body?.title ?? fallback;
}
