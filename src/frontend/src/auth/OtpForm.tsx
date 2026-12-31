import { useState, useRef, useEffect, type SyntheticEvent } from 'react';
import { useTranslation } from 'react-i18next';
import { CheckCircle2, Send } from 'lucide-react';

import { apiFetch, ApiError } from '../api/client';
import { AcceptTerms } from '../components/AcceptTerms';
import { Spinner } from '../components/Spinner';
import { useAuth } from './auth-context';
import { LEGAL_VERSION } from './AuthForms';

interface AuthResponse {
  token: string;
  refreshToken: string;
}

const OTP_LENGTH = 6;
const OTP_SLOTS = ['slot-0', 'slot-1', 'slot-2', 'slot-3', 'slot-4', 'slot-5'] as const;

export function OtpForm({ onSuccess }: Readonly<{ onSuccess: () => void }>) {
  const { t } = useTranslation();
  const { loginWithToken } = useAuth();
  const [phone, setPhone] = useState('');
  const [digits, setDigits] = useState<string[]>(new Array(OTP_LENGTH).fill(''));
  const [sent, setSent] = useState(false);
  const [consent, setConsent] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const digitRefs = useRef<(HTMLInputElement | null)[]>([]);

  const code = digits.join('');
  const isPhoneValid = /^\d{10}$/.test(phone);
  const isCodeValid = /^\d{6}$/.test(code);

  useEffect(() => {
    if (sent) {
      digitRefs.current[0]?.focus();
    }
  }, [sent]);

  const handlePhoneChange = (val: string) => {
    const rawDigits = val.replace(/\D/g, '');
    if (rawDigits.length === 12 && rawDigits.startsWith('52')) {
      setPhone(rawDigits.slice(2));
      return;
    }
    if (rawDigits.length === 13 && rawDigits.startsWith('521')) {
      setPhone(rawDigits.slice(3));
      return;
    }
    setPhone(rawDigits.slice(0, 10));
  };

  const handleDigitChange = (index: number, rawVal: string) => {
    const clean = rawVal.replace(/\D/g, '');
    if (!clean) {
      const next = [...digits];
      next[index] = '';
      setDigits(next);
      return;
    }

    if (clean.length === 1) {
      const next = [...digits];
      next[index] = clean;
      setDigits(next);
      if (index < OTP_LENGTH - 1) {
        digitRefs.current[index + 1]?.focus();
      }
      return;
    }

    const prevChar = digits[index];
    if (clean.length === 2 && prevChar) {
      const newChar = clean.startsWith(prevChar) ? clean[1] : clean[0];
      const next = [...digits];
      next[index] = newChar;
      setDigits(next);
      if (index < OTP_LENGTH - 1) {
        digitRefs.current[index + 1]?.focus();
      }
      return;
    }

    const next = [...digits];
    const chars = clean.slice(0, OTP_LENGTH - index).split('');
    chars.forEach((c, idx) => {
      next[index + idx] = c;
    });
    setDigits(next);
    const targetIdx = Math.min(index + chars.length, OTP_LENGTH - 1);
    digitRefs.current[targetIdx]?.focus();
  };

  const handleKeyDown = (index: number, e: React.KeyboardEvent<HTMLInputElement>) => {
    if (e.key === 'Backspace') {
      if (!digits[index] && index > 0) {
        e.preventDefault();
        const next = [...digits];
        next[index - 1] = '';
        setDigits(next);
        digitRefs.current[index - 1]?.focus();
      } else if (digits[index]) {
        e.preventDefault();
        const next = [...digits];
        next[index] = '';
        setDigits(next);
      }
    } else if (e.key === 'ArrowLeft' && index > 0) {
      e.preventDefault();
      digitRefs.current[index - 1]?.focus();
    } else if (e.key === 'ArrowRight' && index < OTP_LENGTH - 1) {
      e.preventDefault();
      digitRefs.current[index + 1]?.focus();
    }
  };

  const handlePaste = (e: React.ClipboardEvent) => {
    e.preventDefault();
    const pasted = e.clipboardData.getData('text').replace(/\D/g, '').slice(0, OTP_LENGTH);
    if (!pasted) return;
    const next = [...digits];
    const chars = pasted.split('');
    chars.forEach((c, idx) => {
      if (idx < OTP_LENGTH) next[idx] = c;
    });
    setDigits(next);
    const focusIdx = Math.min(chars.length, OTP_LENGTH - 1);
    digitRefs.current[focusIdx]?.focus();
  };

  const getRequestErrorMessage = (err: unknown): string => {
    if (err instanceof ApiError) {
      if (err.status === 503) return t('auth.otp.unavailable');
      if (err.status === 429) return t('auth.otp.cooldown');
      if (err.message.includes('captcha_failed')) return t('auth.captcha');
    }
    return t('auth.error');
  };

  const request = async (e: SyntheticEvent) => {
    e.preventDefault();
    if (!consent || !isPhoneValid) return;
    setBusy(true);
    setError(null);
    try {
      await apiFetch('/auth/otp/request', {
        method: 'POST',
        captchaAction: 'otp_request',
        body: JSON.stringify({ phone }),
      });
      setSent(true);
    } catch (err) {
      setError(getRequestErrorMessage(err));
    } finally {
      setBusy(false);
    }
  };

  const verify = async (e: SyntheticEvent) => {
    e.preventDefault();
    if (!isCodeValid) return;
    setBusy(true);
    setError(null);
    try {
      const res = await apiFetch<AuthResponse>('/auth/otp/verify', {
        method: 'POST',
        body: JSON.stringify({
          phone,
          code,
          termsVersion: LEGAL_VERSION,
          privacyVersion: LEGAL_VERSION,
        }),
      });
      loginWithToken(res.token, res.refreshToken);
      onSuccess();
    } catch {
      setError(t('auth.otp.invalid'));
      digitRefs.current[0]?.focus();
    } finally {
      setBusy(false);
    }
  };

  if (sent) {
    return (
      <form className="form-stack" onSubmit={verify}>
        <p>{t('auth.otp.sent')}</p>
        <fieldset className="otp-group" aria-label={t('auth.otp.code')}>
          <legend className="otp-label">{t('auth.otp.code')}</legend>
          <div className="otp-inputs">
            {OTP_SLOTS.map((slotKey, index) => (
              <input
                key={slotKey}
                ref={(el) => {
                  digitRefs.current[index] = el;
                }}
                type="text"
                inputMode="numeric"
                autoComplete={index === 0 ? 'one-time-code' : 'off'}
                pattern="[0-9]"
                maxLength={2}
                value={digits[index]}
                className={`otp-digit ${digits[index] ? 'filled' : ''}`}
                aria-label={`${t('auth.otp.code')} ${index + 1}`}
                onChange={(e) => handleDigitChange(index, e.target.value)}
                onKeyDown={(e) => handleKeyDown(index, e)}
                onPaste={handlePaste}
                onFocus={(e) => e.target.select()}
                disabled={busy}
              />
            ))}
          </div>
        </fieldset>
        {error && <p role="alert">{error}</p>}
        <button
          type="submit"
          className="btn btn-primary btn-block"
          disabled={busy || !isCodeValid}
          aria-busy={busy}
        >
          {busy ? <Spinner size={16} /> : <CheckCircle2 size={16} aria-hidden="true" />}
          {t('auth.otp.verify')}
        </button>
        <button
          type="button"
          className="linklike"
          disabled={busy}
          onClick={() => {
            setSent(false);
            setDigits(new Array(OTP_LENGTH).fill(''));
            setError(null);
          }}
        >
          {t('auth.otp.resend')}
        </button>
      </form>
    );
  }

  return (
    <form className="form-stack" onSubmit={request}>
      <label>
        {t('auth.otp.phone')}
        <input
          required
          type="tel"
          inputMode="numeric"
          pattern="[0-9]{10}"
          maxLength={10}
          minLength={10}
          value={phone}
          onChange={(e) => handlePhoneChange(e.target.value)}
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
        disabled={busy || !consent || !isPhoneValid}
        aria-busy={busy}
      >
        {busy ? <Spinner size={16} /> : <Send size={16} aria-hidden="true" />}
        {t('auth.otp.send')}
      </button>
    </form>
  );
}
