import { useCallback, useMemo, useState, type ReactNode } from 'react';
import { useQuery, useQueryClient } from '@tanstack/react-query';

import {
  apiFetch,
  ApiError,
  clearSession,
  refreshStore,
  setRememberMe,
  tokenStore,
} from '../api/client';
import { AuthContext, type RegisterInput, type SessionUser } from './auth-context';

interface AuthResponse {
  token: string;
  refreshToken: string;
}

export function AuthProvider({ children }: Readonly<{ children: ReactNode }>) {
  const queryClient = useQueryClient();
  const [hasToken, setHasToken] = useState(() => tokenStore.get() !== null);

  const { data: user, isLoading } = useQuery({
    queryKey: ['me'],
    queryFn: async () => {
      try {
        return await apiFetch<SessionUser>('/me');
      } catch (e) {
        if (e instanceof ApiError && (e.status === 401 || e.status === 403)) clearSession();
        throw e;
      }
    },
    enabled: hasToken,
    retry: false,
    staleTime: 60_000,
  });

  const login = useCallback(
    async (identifier: string, password: string, rememberMe = true) => {
      const res = await apiFetch<AuthResponse>('/auth/login', {
        method: 'POST',
        body: JSON.stringify({ identifier, password, rememberMe }),
      });
      clearSession();
      setRememberMe(rememberMe);
      tokenStore.set(res.token);
      refreshStore.set(res.refreshToken);
      setHasToken(true);
      void queryClient.invalidateQueries({ queryKey: ['me'] });
    },
    [queryClient],
  );

  const register = useCallback(
    async (input: RegisterInput, captchaAction?: string) => {
      const res = await apiFetch<AuthResponse>('/auth/register', {
        method: 'POST',
        captchaAction,
        body: JSON.stringify(input),
      });
      clearSession();
      setRememberMe(false);
      tokenStore.set(res.token);
      refreshStore.set(res.refreshToken);
      setHasToken(true);
      void queryClient.invalidateQueries({ queryKey: ['me'] });
    },
    [queryClient],
  );

  const loginWithToken = useCallback(
    (token: string, refreshToken?: string) => {
      clearSession();
      setRememberMe(true);
      tokenStore.set(token);
      if (refreshToken) refreshStore.set(refreshToken);
      setHasToken(true);
      void queryClient.invalidateQueries({ queryKey: ['me'] });
    },
    [queryClient],
  );

  const logout = useCallback(() => {
    const refreshToken = refreshStore.get();
    if (refreshToken)
      void fetch('/api/auth/logout', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ refreshToken }),
        keepalive: true,
      });
    clearSession();
    setHasToken(false);
    queryClient.clear();
  }, [queryClient]);

  const value = useMemo(
    () => ({
      user: user ?? null,
      loading: hasToken && isLoading,
      login,
      register,
      loginWithToken,
      logout,
    }),
    [user, hasToken, isLoading, login, register, loginWithToken, logout],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
