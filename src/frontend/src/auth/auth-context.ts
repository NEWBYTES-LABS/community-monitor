import { createContext, useContext } from 'react';

export interface SessionUser {
  alias: string;
  email: string;
  phone: string | null;
  level: number;
  role: string;
}

export interface AuthContextValue {
  user: SessionUser | null;
  loading: boolean;
  login: (identifier: string, password: string, rememberMe?: boolean) => Promise<void>;
  register: (input: RegisterInput, captchaAction?: string) => Promise<void>;
  loginWithToken: (token: string, refreshToken?: string) => void;
  logout: () => void;
}

export interface RegisterInput {
  alias: string;
  email: string;
  password: string;
  termsVersion: string;
  privacyVersion: string;
}

export const AuthContext = createContext<AuthContextValue | null>(null);

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth outside AuthProvider');
  return ctx;
}
