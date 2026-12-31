import { useContext, useState, type ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { Check } from 'lucide-react';

import { Modal } from './Modal';
import { ModalIdContext, useModal } from './modal-context';
import { Spinner } from './Spinner';

interface ConfirmModalProps {
  title: ReactNode;
  children?: ReactNode;
  confirmLabel: string;
  onConfirm: () => Promise<unknown>;
}

export function ConfirmModal({
  title,
  children,
  confirmLabel,
  onConfirm,
}: Readonly<ConfirmModalProps>) {
  const { t } = useTranslation();
  const { closeModal } = useModal();
  const modalId = useContext(ModalIdContext);
  const [pending, setPending] = useState(false);
  const [error, setError] = useState(false);

  const run = async () => {
    setPending(true);
    setError(false);
    try {
      await onConfirm();
      closeModal(modalId ?? undefined);
    } catch {
      setPending(false);
      setError(true);
    }
  };

  return (
    <Modal title={title}>
      <div className="form-stack">
        {children}
        {error && <p role="alert">{t('auth.error')}</p>}
        <div className="report-actions">
          <button
            type="button"
            className="btn btn-primary btn-sm"
            disabled={pending}
            aria-busy={pending}
            onClick={run}
          >
            {pending ? <Spinner size={14} /> : <Check size={14} aria-hidden="true" />}
            {confirmLabel}
          </button>
          <button
            type="button"
            className="btn btn-ghost btn-sm"
            disabled={pending}
            onClick={() => closeModal(modalId ?? undefined)}
          >
            {t('form.cancel')}
          </button>
        </div>
      </div>
    </Modal>
  );
}
