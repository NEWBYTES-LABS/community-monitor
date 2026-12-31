import { Trans } from 'react-i18next';

import { LegalDoc } from '../legal/LegalDoc';
import { Modal } from './Modal';
import { useModal } from './modal-context';

export function AcceptTerms() {
  const { openModal } = useModal();

  const openLegal = (docKey: 'privacy' | 'terms') =>
    openModal(
      <Modal wide>
        <LegalDoc docKey={docKey} />
      </Modal>,
    );

  return (
    <span>
      <Trans
        i18nKey="legal.acceptTerms"
        components={{
          terms: <button type="button" className="linklike" onClick={() => openLegal('terms')} />,
          privacy: (
            <button type="button" className="linklike" onClick={() => openLegal('privacy')} />
          ),
        }}
      />
    </span>
  );
}
