import { homeFor, safeRedirect } from './auth.navigation';

describe('auth navigation', () => {
  it('sends each profile to its start page', () => {
    expect(homeFor('Professional')).toBe('/meu-perfil');
    expect(homeFor('Client')).toBe('/buscar');
    expect(homeFor(undefined)).toBe('/buscar');
  });

  it('accepts app paths only as redirects', () => {
    expect(safeRedirect('/pedidos')).toBe('/pedidos');
    expect(safeRedirect('//evil.com')).toBeNull();
    expect(safeRedirect('https://evil.com')).toBeNull();
    expect(safeRedirect(undefined)).toBeNull();
  });
});
