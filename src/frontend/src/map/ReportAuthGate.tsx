import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { ArrowLeft, LogIn, MessageSquare, UserPlus } from 'lucide-react';

import { LoginForm, RegisterForm } from '../auth/AuthForms';
import { OtpForm } from '../auth/OtpForm';

type View = 'pick' | 'login' | 'register' | 'otp';

interface Props {
  onAuthenticated: () => void;
  onBack: () => void;
}

export function ReportAuthGate({ onAuthenticated, onBack }: Readonly<Props>) {
  const { t } = useTranslation();
  const [view, setView] = useState<View>('pick');

  if (view !== 'pick') {
    return (
      <div className="form-stack">
        {view === 'login' && <LoginForm embedded onSuccess={onAuthenticated} />}
        {view === 'register' && <RegisterForm embedded onSuccess={onAuthenticated} />}
        {view === 'otp' && <OtpForm onSuccess={onAuthenticated} />}
        <button type="button" className="linklike" onClick={() => setView('pick')}>
          <ArrowLeft
            size={14}
            style={{ verticalAlign: '-2px', marginRight: '0.25rem' }}
            aria-hidden="true"
          />
          {t('form.back')}
        </button>
      </div>
    );
  }

  return (
    <div className="form-stack">
      <p>{t('report.savePrompt')}</p>
      <button type="button" className="btn btn-primary btn-block" onClick={() => setView('otp')}>
        <MessageSquare size={16} aria-hidden="true" />
        {t('auth.otp.continue')}
      </button>
      <button type="button" className="btn btn-block" onClick={() => setView('login')}>
        <LogIn size={16} aria-hidden="true" />
        {t('auth.login')}
      </button>
      <button type="button" className="btn btn-block" onClick={() => setView('register')}>
        <UserPlus size={16} aria-hidden="true" />
        {t('auth.register')}
      </button>
      <button type="button" className="linklike" onClick={onBack}>
        <ArrowLeft
          size={14}
          style={{ verticalAlign: '-2px', marginRight: '0.25rem' }}
          aria-hidden="true"
        />
        {t('form.back')}
      </button>
    </div>
  );
}
