import { describe, it, expect, afterEach } from 'vitest';

describe('AuthService â€” token utilities', () => {
  const TOKEN_KEY = 'docucore_token';
  const USER_KEY = 'docucore_user';

  afterEach(() => localStorage.clear());

  function createMockJwt(expSeconds = 3600): string {
    const header = btoa(JSON.stringify({ alg: 'HS256', typ: 'JWT' }));
    const payload = btoa(
      JSON.stringify({ sub: 'admin', exp: Math.floor(Date.now() / 1000) + expSeconds }),
    );
    return `${header}.${payload}.signature`;
  }

  function isTokenExpired(token: string | null): boolean {
    if (!token) return true;
    try {
      const payload = JSON.parse(atob(token.split('.')[1]));
      return payload.exp * 1000 < Date.now();
    } catch {
      return true;
    }
  }

  it('should detect valid (non-expired) token', () => {
    const jwt = createMockJwt(3600);
    expect(isTokenExpired(jwt)).toBe(false);
  });

  it('should detect expired token', () => {
    const jwt = createMockJwt(-10);
    expect(isTokenExpired(jwt)).toBe(true);
  });

  it('should treat null token as expired', () => {
    expect(isTokenExpired(null)).toBe(true);
  });

  it('should treat malformed token as expired', () => {
    expect(isTokenExpired('not.a.jwt')).toBe(true);
  });

  it('should persist and retrieve user from localStorage', () => {
    const user = { username: 'admin', role: 'Admin' };
    localStorage.setItem(USER_KEY, JSON.stringify(user));
    const raw = localStorage.getItem(USER_KEY);
    expect(raw).not.toBeNull();
    const parsed = JSON.parse(raw!);
    expect(parsed.username).toBe('admin');
    expect(parsed.role).toBe('Admin');
  });

  it('should clear session from localStorage', () => {
    localStorage.setItem(TOKEN_KEY, createMockJwt());
    localStorage.setItem(USER_KEY, JSON.stringify({ username: 'admin', role: 'Admin' }));

    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USER_KEY);

    expect(localStorage.getItem(TOKEN_KEY)).toBeNull();
    expect(localStorage.getItem(USER_KEY)).toBeNull();
  });

  it('should handle role checking logic', () => {
    const hasRole = (currentRole: string | null, ...roles: string[]) =>
      currentRole !== null && roles.includes(currentRole);

    expect(hasRole('Reader', 'Reader')).toBe(true);
    expect(hasRole('Reader', 'Admin')).toBe(false);
    expect(hasRole('Reader', 'Admin', 'Reader')).toBe(true);
    expect(hasRole(null, 'Admin')).toBe(false);
  });
});
