import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AuthResponse, User } from './auth.models';
import { AuthService, SESSION_STORAGE_KEY } from './auth.service';

const user: User = {
  id: '1',
  name: 'Ana',
  email: 'ana@example.com',
  role: 'Client',
  createdAt: '',
};
const inOneHour = () => new Date(Date.now() + 3_600_000).toISOString();

function setup() {
  TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
  return { auth: TestBed.inject(AuthService), http: TestBed.inject(HttpTestingController) };
}

describe('AuthService', () => {
  beforeEach(() => localStorage.clear());

  it('stores the session after login', () => {
    const { auth, http } = setup();
    let result: User | undefined;
    auth.login({ email: 'ana@example.com', password: 'senha1234' }).subscribe((u) => (result = u));

    const request = http.expectOne('/api/auth/login');
    expect(request.request.method).toBe('POST');
    request.flush({ accessToken: 'jwt', expiresAt: inOneHour(), user } satisfies AuthResponse);

    expect(result).toEqual(user);
    expect(auth.isAuthenticated()).toBe(true);
    expect(auth.accessToken).toBe('jwt');
    expect(JSON.parse(localStorage.getItem(SESSION_STORAGE_KEY)!).user.email).toBe(
      'ana@example.com',
    );
  });

  it('clears everything on logout', () => {
    localStorage.setItem(
      SESSION_STORAGE_KEY,
      JSON.stringify({ accessToken: 'jwt', expiresAt: inOneHour(), user }),
    );
    const { auth } = setup();
    expect(auth.user()?.name).toBe('Ana');

    auth.logout();

    expect(auth.user()).toBeNull();
    expect(localStorage.getItem(SESSION_STORAGE_KEY)).toBeNull();
  });

  it('ignores an expired stored session', () => {
    const past = new Date(Date.now() - 1000).toISOString();
    localStorage.setItem(
      SESSION_STORAGE_KEY,
      JSON.stringify({ accessToken: 'old', expiresAt: past, user }),
    );
    const { auth } = setup();

    expect(auth.isAuthenticated()).toBe(false);
    expect(auth.accessToken).toBeNull();
  });

  it('ignores a corrupted stored session', () => {
    localStorage.setItem(SESSION_STORAGE_KEY, '{not json');
    const { auth } = setup();
    expect(auth.isAuthenticated()).toBe(false);
  });

  it('refreshes the user from /me on startup', async () => {
    localStorage.setItem(
      SESSION_STORAGE_KEY,
      JSON.stringify({ accessToken: 'jwt', expiresAt: inOneHour(), user }),
    );
    const { auth, http } = setup();

    const restoring = auth.restoreSession();
    http.expectOne('/api/auth/me').flush({ ...user, name: 'Ana Souza' });
    await restoring;

    expect(auth.user()?.name).toBe('Ana Souza');
  });
});
