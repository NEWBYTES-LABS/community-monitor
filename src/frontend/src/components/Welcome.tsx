import { useState } from 'react';
import { Trans, useTranslation } from 'react-i18next';

import { RegisterForm } from '../auth/AuthForms';
import { config } from '../config';
import { Modal } from './Modal';
import { useModal } from './modal-context';
import { useAppModals } from './useAppModals';

export function WelcomeBody({
  onHideForeverChange,
}: Readonly<{
  onHideForeverChange?: (hide: boolean) => void;
}>) {
  const { t, i18n } = useTranslation();
  const { closeModal, replaceModal } = useModal();
  const { openLegal } = useAppModals();
  const [hideForever, setHideForever] = useState(false);

  return (
    <div className="welcome form-stack">
      <p className="welcome-body">
        {t('welcome.body', {
          appName: config.appNameFor(i18n.language),
          locality: config.localityName,
        })}
      </p>
      <p className="welcome-anon">{t('welcome.anon')}</p>
      <p className="welcome-legal">
        <Trans
          i18nKey="welcome.legal"
          components={{
            terms: <button type="button" className="linklike" onClick={() => openLegal('terms')} />,
            privacy: (
              <button type="button" className="linklike" onClick={() => openLegal('privacy')} />
            ),
          }}
        />
      </p>
      <label className="consent">
        <input
          type="checkbox"
          checked={hideForever}
          onChange={(e) => {
            setHideForever(e.target.checked);
            onHideForeverChange?.(e.target.checked);
          }}
        />
        {t('welcome.dontShow')}
      </label>
      <button type="button" className="btn btn-primary btn-block" onClick={() => closeModal()}>
        {t('welcome.explore')}
      </button>
      <button
        type="button"
        className="btn btn-ghost btn-block"
        onClick={() =>
          replaceModal(
            <Modal title={t('auth.register')}>
              <RegisterForm />
            </Modal>,
          )
        }
      >
        {t('welcome.join')}
      </button>
    </div>
  );
}
