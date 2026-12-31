import { useState, type ReactNode, type SyntheticEvent } from 'react';
import { useTranslation } from 'react-i18next';
import { LogIn, Send, UserPlus } from 'lucide-react';

import { apiFetch, ApiError, getRememberMe } from '../api/client';
import { useAuth } from './auth-context';
import { AcceptTerms } from '../components/AcceptTerms';
import { Modal } from '../components/Modal';
import { useModal } from '../components/modal-context';
import { Spinner } from '../components/Spinner';

export const LEGAL_VERSION = 'v3';

export interface LoginFormProps {
  onSuccess?: () => void;
  embedded?: boolean;
  notice?: ReactNode;
}

export interface RegisterFormProps {
  onSuccess?: () => void;
  embedded?: boolean;
}

export function LoginForm({ onSuccess, embedded, notice }: Readonly<LoginFormProps> = {}) {
  const { t } = useTranslation();
  const { login } = useAuth();
  const { closeAll, replaceModal } = useModal();
  const [identifier, setIdentifier] = useState('');
  const [password, setPassword] = useState('');
  const [remember, setRemember] = useState(getRememberMe);
  const [error, setError] = useState(false);
  const [busy, setBusy] = useState(false);

  const submit = async (e: SyntheticEvent) => {
    e.preventDefault();
    setBusy(true);
    setError(false);
    try {
      await login(identifier, password, remember);
      (onSuccess ?? closeAll)();
    } catch {
      setError(true);
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="form-stack">
      {notice}
      <form onSubmit={submit}>
        <label>
          {t('auth.identifier')}
          <input
            required
            value={identifier}
            onChange={(e) => setIdentifier(e.target.value)}
            autoComplete="username"
          />
        </label>
        <label>
          {t('auth.password')}
          <input
            required
            type="password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            autoComplete="current-password"
          />
        </label>
        <label className="consent">
          <input
            type="checkbox"
            role="switch"
            className="switch-input"
            checked={remember}
            onChange={(e) => setRemember(e.target.checked)}
          />
          <span className="switch-track" aria-hidden="true" />
          {t('auth.rememberMe')}
        </label>
        {error && <p role="alert">{t('auth.error')}</p>}
        <button
          type="submit"
          className="btn btn-primary btn-block"
          disabled={busy}
          aria-busy={busy}
        >
          {busy ? <Spinner size={16} /> : <LogIn size={16} aria-hidden="true" />}
          {t('auth.login')}
        </button>
      </form>
      <p className="form-foot">
        <button
          type="button"
          className="linklike"
          onClick={() =>
            replaceModal(
              <Modal title={t('auth.forgotTitle')}>
                <ForgotPasswordForm />
              </Modal>,
            )
          }
        >
          {t('auth.forgot')}
        </button>
      </p>
      <p className="divider">
        <span>{t('auth.or')}</span>
      </p>
      <a className="btn btn-google btn-block" href="/api/auth/google/login?returnUrl=/">
        <svg width="20" height="20" viewBox="0 0 48 48" aria-hidden="true">
          <path
            fill="#FFC107"
            d="M43.6 20.1H42V20H24v8h11.3C33.7 32.7 29.2 36 24 36c-6.6 0-12-5.4-12-12s5.4-12 12-12c3.1 0 5.9 1.2 8 3l5.7-5.7C34.3 6.1 29.4 4 24 4 13 4 4 13 4 24s9 20 20 20 20-9 20-20c0-1.3-.1-2.6-.4-3.9z"
          />
          <path
            fill="#FF3D00"
            d="M6.3 14.7l6.6 4.8C14.7 15.1 19 12 24 12c3.1 0 5.9 1.2 8 3l5.7-5.7C34.3 6.1 29.4 4 24 4 16.3 4 9.7 8.3 6.3 14.7z"
          />
          <path
            fill="#4CAF50"
            d="M24 44c5.2 0 9.9-2 13.4-5.2l-6.2-5.2C29.2 35.1 26.7 36 24 36c-5.2 0-9.6-3.3-11.3-8l-6.5 5C9.5 39.6 16.2 44 24 44z"
          />
          <path
            fill="#1976D2"
            d="M43.6 20.1H42V20H24v8h11.3c-.8 2.2-2.2 4.2-4.1 5.6l6.2 5.2C36.9 39.2 44 34 44 24c0-1.3-.1-2.6-.4-3.9z"
          />
        </svg>
        {t('auth.google')}
      </a>
      {!embedded && (
        <p className="form-foot">
          {t('auth.noAccount')}{' '}
          <button
            type="button"
            className="linklike"
            onClick={() =>
              replaceModal(
                <Modal title={t('auth.register')}>
                  <RegisterForm />
                </Modal>,
              )
            }
          >
            {t('nav.register')}
          </button>
        </p>
      )}
    </div>
  );
}

export function ForgotPasswordForm() {
  const { t } = useTranslation();
  const { replaceModal } = useModal();
  const [email, setEmail] = useState('');
  const [sent, setSent] = useState(false);
  const [error, setError] = useState(false);
  const [busy, setBusy] = useState(false);

  const submit = async (e: SyntheticEvent) => {
    e.preventDefault();
    setBusy(true);
    setError(false);
    try {
      await apiFetch('/auth/password/forgot', {
        method: 'POST',
        captchaAction: 'password_reset',
        body: JSON.stringify({ email }),
      });
      setSent(true);
    } catch {
      setError(true);
    } finally {
      setBusy(false);
    }
  };

  if (sent) {
    return (
      <div className="form-stack">
        <p>{t('auth.resetSent')}</p>
        <p className="form-foot">
          <button
            type="button"
            className="linklike"
            onClick={() =>
              replaceModal(
                <Modal title={t('auth.login')}>
                  <LoginForm />
                </Modal>,
              )
            }
          >
            {t('auth.backToLogin')}
          </button>
        </p>
      </div>
    );
  }

  return (
    <div className="form-stack">
      <p className="form-foot">{t('auth.forgotHint')}</p>
      <form onSubmit={submit}>
        <label>
          {t('auth.email')}
          <input
            required
            type="email"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            autoComplete="email"
          />
        </label>
        {error && <p role="alert">{t('auth.error')}</p>}
        <button
          type="submit"
          className="btn btn-primary btn-block"
          disabled={busy}
          aria-busy={busy}
        >
          {busy ? <Spinner size={16} /> : <Send size={16} aria-hidden="true" />}
          {t('auth.sendReset')}
        </button>
      </form>
    </div>
  );
}

export function RegisterForm({ onSuccess, embedded }: Readonly<RegisterFormProps> = {}) {
  const { t } = useTranslation();
  const { register } = useAuth();
  const { closeAll, replaceModal } = useModal();
  const [form, setForm] = useState({ alias: '', email: '', password: '' });
  const [consent, setConsent] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const set = (key: keyof typeof form) => (e: { target: { value: string } }) =>
    setForm((f) => ({ ...f, [key]: e.target.value }));

  const submit = async (e: SyntheticEvent) => {
    e.preventDefault();
    if (!consent) return;
    setBusy(true);
    setError(null);
    try {
      await register(
        {
          alias: form.alias,
          email: form.email,
          password: form.password,
          termsVersion: LEGAL_VERSION,
          privacyVersion: LEGAL_VERSION,
        },
        'register',
      );
      (onSuccess ?? closeAll)();
    } catch (err) {
      setError(
        err instanceof ApiError && err.message.includes('captcha_failed')
          ? t('auth.captcha')
          : t('auth.error'),
      );
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="form-stack">
      <form onSubmit={submit}>
        <label>
          {t('auth.alias')}
          <input required value={form.alias} onChange={set('alias')} maxLength={64} />
        </label>
        <label>
          {t('auth.email')}
          <input required type="email" value={form.email} onChange={set('email')} />
        </label>
        <label>
          {t('auth.password')}
          <input
            required
            type="password"
            minLength={8}
            value={form.password}
            onChange={set('password')}
            autoComplete="new-password"
            placeholder={t('auth.passwordHint')}
          />
        </label>
        <label className="consent">
          <input
            required
            type="checkbox"
            checked={consent}
            onChange={(e) => setConsent(e.target.checked)}
          />
          <AcceptTerms />
        </label>
        {error && <p role="alert">{error}</p>}
        <button
          type="submit"
          className="btn btn-primary btn-block"
          disabled={busy || !consent}
          aria-busy={busy}
        >
          {busy ? <Spinner size={16} /> : <UserPlus size={16} aria-hidden="true" />}
          {t('auth.register')}
        </button>
      </form>
      {!embedded && (
        <p className="form-foot">
          {t('auth.hasAccount')}{' '}
          <button
            type="button"
            className="linklike"
            onClick={() =>
              replaceModal(
                <Modal title={t('auth.login')}>
                  <LoginForm />
                </Modal>,
              )
            }
          >
            {t('nav.login')}
          </button>
        </p>
      )}
    </div>
  );
}
