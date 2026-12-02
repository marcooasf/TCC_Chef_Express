import { HttpErrorResponse } from '@angular/common/http';

/** RFC 7807 body returned by the API (ValidationProblemDetails when `errors` is present). */
export interface ProblemDetails {
  title?: string;
  status?: number;
  detail?: string;
  code?: string;
  errors?: Record<string, string[]>;
}

export interface ApiError {
  status: number;
  /** Message to show the user (pt-BR, already written by the API when available). */
  message: string;
  code?: string;
  /** Field errors keyed by JSON field name (camelCase). */
  fieldErrors: Record<string, string>;
}

const CONNECTION_MESSAGE =
  'Não foi possível conectar ao servidor. Verifique sua conexão e tente novamente.';
const GENERIC_MESSAGE = 'Algo deu errado. Tente novamente em instantes.';

export function toApiError(error: unknown): ApiError {
  if (!(error instanceof HttpErrorResponse)) {
    return { status: 0, message: GENERIC_MESSAGE, fieldErrors: {} };
  }
  if (error.status === 0) {
    return { status: 0, message: CONNECTION_MESSAGE, fieldErrors: {} };
  }

  const body = (typeof error.error === 'object' && error.error) as ProblemDetails | false;
  const fieldErrors: Record<string, string> = {};
  if (body && body.errors) {
    for (const [field, messages] of Object.entries(body.errors)) {
      if (messages?.length) fieldErrors[camelCase(field)] = messages.join(' ');
    }
  }

  return {
    status: error.status,
    message:
      (body && (body.detail || body.title)) ||
      (error.status >= 500 ? GENERIC_MESSAGE : CONNECTION_MESSAGE),
    code: body ? body.code : undefined,
    fieldErrors,
  };
}

function camelCase(field: string): string {
  return field ? field[0].toLowerCase() + field.slice(1) : field;
}
