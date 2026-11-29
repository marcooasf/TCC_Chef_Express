import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { App } from './app';
import { SESSION_STORAGE_KEY } from './core/auth/auth.service';

describe('App shell', () => {
  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      imports: [App],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
  });

  it('shows the sign-in actions to guests', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Chef Express');
    expect(text).toContain('Criar conta');
    expect(text).not.toContain('Meus pedidos');
  });

  it('shows the professional navigation when logged in as a professional', async () => {
    localStorage.setItem(
      SESSION_STORAGE_KEY,
      JSON.stringify({
        accessToken: 't',
        expiresAt: new Date(Date.now() + 60_000).toISOString(),
        user: {
          id: '1',
          name: 'Ana Souza',
          email: 'ana@example.com',
          role: 'Professional',
          createdAt: '',
        },
      }),
    );
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Meu perfil e agenda');
    expect(text).toContain('Ana Souza');
    expect(text).not.toContain('Criar conta');
  });
});
