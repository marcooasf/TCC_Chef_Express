import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from './auth.service';

const API_PREFIX = `${environment.apiUrl}/api/`;
const CREDENTIAL_ENDPOINTS = ['/api/auth/login', '/api/auth/register'];
/** Startup session check: an expired session just ends quietly, without leaving the page. */
const SESSION_CHECK_ENDPOINT = '/api/auth/me';

/** Sends the JWT to our API and ends the session when the API rejects it (401). */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith(API_PREFIX)) return next(request);

  const auth = inject(AuthService);
  const router = inject(Router);
  const token = auth.accessToken;
  const authorized = token
    ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : request;

  return next(authorized).pipe(
    catchError((error: unknown) => {
      const isCredentialCall = CREDENTIAL_ENDPOINTS.some((path) => request.url.endsWith(path));
      if (
        error instanceof HttpErrorResponse &&
        error.status === 401 &&
        token &&
        !isCredentialCall
      ) {
        auth.logout();
        if (request.url.endsWith(SESSION_CHECK_ENDPOINT)) return throwError(() => error);
        void router.navigate(['/entrar'], {
          queryParams: { redirect: router.url, sessao: 'expirada' },
        });
      }
      return throwError(() => error);
    }),
  );
};
