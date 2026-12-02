import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { UserRole } from './auth.models';
import { homeFor } from './auth.navigation';
import { AuthService } from './auth.service';

/** Logged-in users only; others go to the login page and come back afterwards. */
export const authGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  if (auth.accessToken) return true;
  return inject(Router).createUrlTree(['/entrar'], { queryParams: { redirect: state.url } });
};

/** Login/sign-up pages: a logged-in user is sent to their start page. */
export const guestGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  if (!auth.accessToken) return true;
  return inject(Router).parseUrl(homeFor(auth.user()?.role));
};

/** Restricts a route to one profile (use after authGuard). */
export function roleGuard(role: UserRole): CanActivateFn {
  return () => {
    const auth = inject(AuthService);
    return auth.hasRole(role) || inject(Router).parseUrl(homeFor(auth.user()?.role));
  };
}
