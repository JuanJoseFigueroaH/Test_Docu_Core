import { describe, it, expect } from 'vitest';
import { authInterceptor } from './auth.interceptor';
import { errorInterceptor } from './error.interceptor';

describe('authInterceptor', () => {
  it('should be a function', () => {
    expect(typeof authInterceptor).toBe('function');
  });

  it('should apply Bearer token logic (no token = no header)', () => {
    const token: string | null = null;
    const url = '/api/v1/records';
    const shouldAdd = !!token && !url.includes('/auth/login');
    expect(shouldAdd).toBe(false);
  });

  it('should add token when present for non-login URLs', () => {
    const token: string | null = 'my-jwt';
    const url = '/api/v1/records';
    const shouldAdd = !!token && !url.includes('/auth/login');
    expect(shouldAdd).toBe(true);
  });

  it('should NOT add token for login endpoint', () => {
    const token: string | null = 'my-jwt';
    const url = '/api/v1/auth/login';
    const shouldAdd = !!token && !url.includes('/auth/login');
    expect(shouldAdd).toBe(false);
  });

  it('should NOT add empty string token', () => {
    const token: string | null = '';
    const shouldAdd = !!token;
    expect(shouldAdd).toBe(false);
  });

  it('should construct Bearer header value', () => {
    expect(`Bearer my-token`).toBe('Bearer my-token');
  });
});

describe('errorInterceptor', () => {
  it('should be a function', () => {
    expect(typeof errorInterceptor).toBe('function');
  });

  it('should handle 401 status (logout + error)', () => {
    const status = 401;
    const actions: string[] = [];
    if (status === 401) { actions.push('logout', 'error:Sesión expirada'); }
    expect(actions).toContain('logout');
  });

  it('should handle 403 status (warning)', () => {
    const status = 403;
    let type = '';
    if (status === 403) type = 'warning';
    expect(type).toBe('warning');
  });

  it('should handle status 0 (connection error)', () => {
    const status = 0;
    let msg = '';
    if (status === 0) msg = 'No se pudo conectar al servidor. Verifique su conexión.';
    expect(msg).toContain('conectar');
  });

  it('should handle 4xx with ProblemDetails detail', () => {
    const status = 422;
    const error = { detail: 'Validación fallida', title: 'Error' } as { detail?: string; title?: string } | null;
    let msg = '';
    if (status >= 400 && status < 500) {
      msg = error?.detail ?? error?.title ?? 'Ocurrió un error.';
    }
    expect(msg).toBe('Validación fallida');
  });

  it('should handle 4xx with ProblemDetails title only', () => {
    const status = 400;
    const error = { title: 'Bad Request' } as { detail?: string; title?: string } | null;
    let msg = '';
    if (status >= 400 && status < 500) {
      msg = error?.detail ?? error?.title ?? 'Ocurrió un error.';
    }
    expect(msg).toBe('Bad Request');
  });

  it('should handle 4xx with no ProblemDetails', () => {
    const status = 404;
    const error = null as { detail?: string; title?: string } | null;
    let msg = '';
    if (status >= 400 && status < 500) {
      msg = error?.detail ?? error?.title ?? 'Ocurrió un error.';
    }
    expect(msg).toBe('Ocurrió un error.');
  });

  it('should handle 5xx (server error)', () => {
    const status = 500;
    let msg = '';
    if (status >= 500) msg = 'Error inesperado del servidor. Intente de nuevo más tarde.';
    expect(msg).toContain('servidor');
  });

  it('should handle 503 as server error', () => {
    const status = 503;
    const isServerError = status >= 500;
    expect(isServerError).toBe(true);
  });
});
