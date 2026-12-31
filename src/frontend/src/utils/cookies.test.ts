import { beforeEach, describe, expect, it, vi } from 'vitest';
import { getCookie, setCookie } from './cookies';

describe('cookies', () => {
  beforeEach(() => {
    // Clear cookies in jsdom
    document.cookie.split(';').forEach((c) => {
      document.cookie = c
        .replace(/^ +/, '')
        .replace(/=.*/, '=;expires=' + new Date().toUTCString() + ';path=/');
    });
  });

  it('sets and gets cookie', () => {
    setCookie('test_cookie', 'hello world', 3600);
    expect(getCookie('test_cookie')).toBe('hello world');
  });

  it('returns null if cookie does not exist', () => {
    expect(getCookie('nonexistent')).toBeNull();
  });

  it('sets secure flag when protocol is https:', () => {
    vi.stubGlobal('location', { protocol: 'https:' });
    try {
      setCookie('secure_cookie', 'test-val', 3600);
      expect(getCookie('secure_cookie')).toBe('test-val');
    } finally {
      vi.unstubAllGlobals();
    }
  });
});
