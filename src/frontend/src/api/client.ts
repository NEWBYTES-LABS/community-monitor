import { getCaptchaToken } from '../utils/recaptcha';

const TOKEN_KEY = 'cm-token';
const REFRESH_KEY = 'cm-refresh';
const REMEMBER_KEY = 'cm-remember';

const activeStore = (): Storage =>
  localStorage.getItem(REMEMBER_KEY) === '1' ? localStorage : sessionStorage;

export const getRememberMe = () => localStorage.getItem(REMEMBER_KEY) === '1';

export const setRememberMe = (remember: boolean) =>
  localStorage.setItem(REMEMBER_KEY, remember ? '1' : '0');

export const tokenStore = {
  get: () => activeStore().getItem(TOKEN_KEY),
  set: (token: string) => activeStore().setItem(TOKEN_KEY, token),
  clear: () => {
    localStorage.removeItem(TOKEN_KEY);
    sessionStorage.removeItem(TOKEN_KEY);
  },
};

export const refreshStore = {
  get: () => activeStore().getItem(REFRESH_KEY),
  set: (token: string) => activeStore().setItem(REFRESH_KEY, token),
  clear: () => {
    localStorage.removeItem(REFRESH_KEY);
    sessionStorage.removeItem(REFRESH_KEY);
  },
};

export function clearSession() {
  tokenStore.clear();
  refreshStore.clear();
}

export class ApiError extends Error {
  constructor(
    public status: number,
    message: string,
  ) {
    super(message);
  }
}

type RefreshResult = 'ok' | 'denied' | 'error';

let refreshing: Promise<RefreshResult> | null = null;

async function tryRefresh(): Promise<RefreshResult> {
  const refreshToken = refreshStore.get();
  if (!refreshToken) return 'denied';
  try {
    const res = await fetch('/api/auth/refresh', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ refreshToken }),
    });
    if (res.status === 401 || res.status === 403) return 'denied';
    if (!res.ok) return 'error';
    const body = (await res.json()) as { token: string; refreshToken: string };
    tokenStore.set(body.token);
    refreshStore.set(body.refreshToken);
    return 'ok';
  } catch {
    return 'error';
  }
}

type ApiInit = RequestInit & { captchaAction?: string };

export async function apiFetch<T>(path: string, init: ApiInit = {}): Promise<T> {
  const { captchaAction, ...rest } = init;
  const send = async () => {
    const captcha = captchaAction ? await getCaptchaToken(captchaAction) : null;
    return fetch(`/api${path}`, {
      ...rest,
      headers: {
        'Content-Type': 'application/json',
        ...(tokenStore.get() ? { Authorization: `Bearer ${tokenStore.get()}` } : {}),
        ...(captcha ? { 'X-Recaptcha-Token': captcha } : {}),
        ...rest.headers,
      },
    });
  };

  let res = await send();
  let refreshOutcome: RefreshResult | null = null;
  if (res.status === 401 && refreshStore.get()) {
    refreshing ??= tryRefresh().finally(() => (refreshing = null));
    refreshOutcome = await refreshing;
    if (refreshOutcome === 'ok') res = await send();
  }
  if (!res.ok) {
    if (res.status === 401 && refreshOutcome !== 'error') clearSession();
    throw new ApiError(res.status, await res.text());
  }
  if (res.status === 204) return undefined as T;
  return res.json() as Promise<T>;
}
