import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { authInterceptor } from './auth.interceptor';
import { AuthService, SESSION_STORAGE_KEY } from './auth.service';

function setup(loggedIn: boolean) {
  localStorage.clear();
  if (loggedIn) {
    localStorage.setItem(
      SESSION_STORAGE_KEY,
      JSON.stringify({
        accessToken: 'jwt',
        expiresAt: new Date(Date.now() + 60_000).toISOString(),
        user: { id: '1', name: 'Ana', email: 'a@b.com', role: 'Client', createdAt: '' },
      }),
    );
  }
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      provideHttpClient(withInterceptors([authInterceptor])),
      provideHttpClientTesting(),
    ],
  });
  return {
    client: TestBed.inject(HttpClient),
    http: TestBed.inject(HttpTestingController),
    auth: TestBed.inject(AuthService),
    router: TestBed.inject(Router),
  };
}

describe('authInterceptor', () => {
  it('adds the bearer token to API calls', () => {
    const { client, http } = setup(true);
    client.get('/api/orders').subscribe();
    expect(http.expectOne('/api/orders').request.headers.get('Authorization')).toBe('Bearer jwt');
  });

  it('does not send the token to other hosts', () => {
    const { client, http } = setup(true);
    client.get('https://example.com/api/x').subscribe();
    expect(http.expectOne('https://example.com/api/x').request.headers.has('Authorization')).toBe(
      false,
    );
  });

  it('ends the session and goes to login on 401', () => {
    const { client, http, auth, router } = setup(true);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    client.get('/api/orders').subscribe({ error: () => undefined });
    http.expectOne('/api/orders').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(auth.isAuthenticated()).toBe(false);
    expect(navigate).toHaveBeenCalledWith(
      ['/entrar'],
      expect.objectContaining({
        queryParams: expect.objectContaining({ sessao: 'expirada' }),
      }),
    );
  });

  it('keeps the user on the page when a wrong password returns 401', () => {
    const { client, http, router } = setup(false);
    const navigate = vi.spyOn(router, 'navigate');

    client.post('/api/auth/login', {}).subscribe({ error: () => undefined });
    http.expectOne('/api/auth/login').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(navigate).not.toHaveBeenCalled();
  });
});
