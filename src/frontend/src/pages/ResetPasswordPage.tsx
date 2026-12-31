import { useState, type ReactNode, type SyntheticEvent } from 'react';
import { useTranslation } from 'react-i18next';
import { useLocation, useNavigate } from 'react-router-dom';
import { ArrowLeft, KeyRound } from 'lucide-react';

import { apiFetch } from '../api/client';
import { Spinner } from '../components/Spinner';
import { useAppModals } from '../components/useAppModals';

export function ResetPasswordPage() {
  const { t } = useTranslation();
  const { hash } = useLocation();
  const navigate = useNavigate();
  const { openLogin } = useAppModals();
  let token = '';
  try {
    token = hash.startsWith('#') ? decodeURIComponent(hash.slice(1)) : '';
  } catch {
    token = '';
  }

  const backToLogin = (notice?: ReactNode) => {
    navigate('/', { replace: true });
    openLogin(notice);
  };

  const [password, setPassword] = useState('');
  const [confirm, setConfirm] = useState('');
  const [error, setError] = useState<'invalid' | 'mismatch' | null>(null);
  const [busy, setBusy] = useState(false);

  const submit = async (e: SyntheticEvent) => {
    e.preventDefault();
    if (password !== confirm) {
      setError('mismatch');
      return;
    }
    setBusy(true);
    setError(null);
    try {
      await apiFetch('/auth/password/reset', {
        method: 'POST',
        body: JSON.stringify({ token, password }),
      });
      backToLogin(<p>{t('auth.resetSuccess')}</p>);
    } catch {
      setError('invalid');
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="page" style={{ maxWidth: '26rem' }}>
      {!token || error === 'invalid' ? (
        <>
          <h2>{t('auth.resetTitle')}</h2>
          <p role="alert">{t('auth.resetInvalid')}</p>
          <button type="button" className="btn btn-primary" onClick={() => backToLogin()}>
            <ArrowLeft size={16} aria-hidden="true" />
            {t('auth.backToLogin')}
          </button>
        </>
      ) : (
        <>
          <h2>{t('auth.resetTitle')}</h2>
          <form onSubmit={submit} className="form-stack">
            <label>
              {t('auth.newPassword')}
              <input
                required
                type="password"
                minLength={8}
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                autoComplete="new-password"
                placeholder={t('auth.passwordHint')}
              />
            </label>
            <label>
              {t('auth.confirmPassword')}
              <input
                required
                type="password"
                minLength={8}
                value={confirm}
                onChange={(e) => setConfirm(e.target.value)}
                autoComplete="new-password"
              />
            </label>
            {error === 'mismatch' && <p role="alert">{t('auth.passwordMismatch')}</p>}
            <button
              type="submit"
              className="btn btn-primary btn-block"
              disabled={busy}
              aria-busy={busy}
            >
              {busy ? <Spinner size={16} /> : <KeyRound size={16} aria-hidden="true" />}
              {t('auth.reset')}
            </button>
          </form>
        </>
      )}
    </div>
  );
}
