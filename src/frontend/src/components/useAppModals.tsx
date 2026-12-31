import { useCallback, type ReactNode } from 'react';
import { useTranslation } from 'react-i18next';

import { LoginForm, RegisterForm } from '../auth/AuthForms';
import { LegalDoc } from '../legal/LegalDoc';
import { DeployCityBody } from './DeployCityBody';
import { Modal } from './Modal';
import { useModal } from './modal-context';

export type LegalDocKey = 'privacy' | 'terms' | 'cookies';

export function useAppModals() {
  const { t } = useTranslation();
  const { openModal } = useModal();

  const openLogin = useCallback(
    (notice?: ReactNode) =>
      openModal(
        <Modal title={t('auth.login')}>
          <LoginForm notice={notice} />
        </Modal>,
      ),
    [openModal, t],
  );

  const openRegister = useCallback(
    () =>
      openModal(
        <Modal title={t('auth.register')}>
          <RegisterForm />
        </Modal>,
      ),
    [openModal, t],
  );

  const openLegal = useCallback(
    (docKey: LegalDocKey) =>
      openModal(
        <Modal wide>
          <LegalDoc docKey={docKey} />
        </Modal>,
      ),
    [openModal],
  );

  const openDeployCity = useCallback(
    () =>
      openModal(
        <Modal title={t('deployCta.title')}>
          <DeployCityBody />
        </Modal>,
      ),
    [openModal, t],
  );

  return { openLogin, openRegister, openLegal, openDeployCity };
}
