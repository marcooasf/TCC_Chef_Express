import { UserRole } from './auth.models';

/** Where each profile lands after logging in. */
export function homeFor(role: UserRole | undefined): string {
  return role === 'Professional' ? '/meu-perfil' : '/buscar';
}

/** Only same-app paths are allowed as post-login redirects (blocks open redirects). */
export function safeRedirect(url: string | null | undefined): string | null {
  return url && url.startsWith('/') && !url.startsWith('//') ? url : null;
}
