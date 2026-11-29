import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { firstValueFrom, map, Observable, tap, timeout } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthResponse, LoginRequest, RegisterRequest, User, UserRole } from './auth.models';

export const SESSION_STORAGE_KEY = 'chefexpress.session';

interface StoredSession {
  accessToken: string;
  expiresAt: string;
  user: User;
}

/** Holds the JWT session (localStorage) and exposes the current user as signals. */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api/auth`;
  private readonly session = signal<StoredSession | null>(readStoredSession());

  readonly user = computed(() => this.session()?.user ?? null);
  readonly isAuthenticated = computed(() => this.session() !== null);

  /** Current token, or null when missing or expired. */
  get accessToken(): string | null {
    const session = this.session();
    if (!session) return null;
    if (isExpired(session.expiresAt)) {
      this.logout();
      return null;
    }
    return session.accessToken;
  }

  hasRole(role: UserRole): boolean {
    return this.user()?.role === role;
  }

  login(request: LoginRequest): Observable<User> {
    return this.http.post<AuthResponse>(`${this.baseUrl}/login`, request).pipe(
      tap((response) => this.store(response)),
      map((response) => response.user),
    );
  }

  register(request: RegisterRequest): Observable<User> {
    return this.http.post<AuthResponse>(`${this.baseUrl}/register`, request).pipe(
      tap((response) => this.store(response)),
      map((response) => response.user),
    );
  }

  logout(): void {
    localStorage.removeItem(SESSION_STORAGE_KEY);
    this.session.set(null);
  }

  /**
   * Runs at startup: confirms the stored token with GET /me and refreshes the user.
   * A 401 clears the session (via the interceptor); other errors keep it (API may be down).
   */
  async restoreSession(): Promise<void> {
    if (!this.accessToken) return;
    try {
      const user = await firstValueFrom(
        this.http.get<User>(`${this.baseUrl}/me`).pipe(timeout(5000)),
      );
      const current = this.session();
      if (current) this.persist({ ...current, user });
    } catch {
      // Handled by the interceptor (401) or ignored (offline).
    }
  }

  private store(response: AuthResponse): void {
    this.persist({
      accessToken: response.accessToken,
      expiresAt: response.expiresAt,
      user: response.user,
    });
  }

  private persist(session: StoredSession): void {
    localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(session));
    this.session.set(session);
  }
}

function readStoredSession(): StoredSession | null {
  try {
    const raw = localStorage.getItem(SESSION_STORAGE_KEY);
    if (!raw) return null;
    const session = JSON.parse(raw) as StoredSession;
    if (!session?.accessToken || !session.user || isExpired(session.expiresAt)) {
      localStorage.removeItem(SESSION_STORAGE_KEY);
      return null;
    }
    return session;
  } catch {
    localStorage.removeItem(SESSION_STORAGE_KEY);
    return null;
  }
}

function isExpired(expiresAt: string): boolean {
  const time = Date.parse(expiresAt);
  return Number.isNaN(time) || time <= Date.now();
}
