import { useContext, useRef, useState, type SyntheticEvent } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { ShieldAlert } from 'lucide-react';

import { apiFetch } from '../api/client';
import { invalidateMapData } from '../map/mapQueries';
import { ModalIdContext, useModal } from './modal-context';
import { Spinner } from './Spinner';
import { stripImageMetadata } from '../utils/image';

const EVIDENCE_TYPES = ['image/jpeg', 'image/png', 'image/webp', 'application/pdf'];

export function PromoteForm({ reportId }: Readonly<{ reportId: string }>) {
  const { t } = useTranslation();
  const queryClient = useQueryClient();
  const { closeModal } = useModal();
  const modalId = useContext(ModalIdContext);
  const promotedRef = useRef(false);
  const [folio, setFolio] = useState('');
  const [evidence, setEvidence] = useState<File | null>(null);

  const promote = useMutation({
    mutationFn: async () => {
      if (!promotedRef.current) {
        await apiFetch(`/reports/${reportId}/promote`, {
          method: 'POST',
          body: JSON.stringify({ authorityFolio: folio.trim() }),
        });
        promotedRef.current = true;
      }
      if (evidence) {
        const clean = await stripImageMetadata(evidence);
        const presign = await apiFetch<{ url: string; key: string }>(
          `/reports/${reportId}/evidence/presign`,
          {
            method: 'POST',
            body: JSON.stringify({ contentType: clean.type, kind: 'AUTHORITY_DOC' }),
          },
        );
        const upload = await fetch(presign.url, {
          method: 'PUT',
          body: clean,
          headers: { 'Content-Type': clean.type },
        });
        if (!upload.ok) throw new Error(`upload_failed:${upload.status}`);
        await apiFetch(`/reports/${reportId}/evidence`, {
          method: 'POST',
          body: JSON.stringify({
            key: presign.key,
            kind: 'AUTHORITY_DOC',
            contentType: clean.type,
          }),
        });
      }
    },
    onSuccess: () => {
      void invalidateMapData(queryClient);
      closeModal(modalId ?? undefined);
    },
  });

  const submit = (e: SyntheticEvent) => {
    e.preventDefault();
    promote.mutate();
  };

  return (
    <form className="form-stack" onSubmit={submit}>
      <label>
        {t('form.authorityFolio')}
        <input required value={folio} onChange={(e) => setFolio(e.target.value)} maxLength={64} />
      </label>
      <label>
        {t('form.evidence')}
        <input
          type="file"
          accept={EVIDENCE_TYPES.join(',')}
          onChange={(e) => setEvidence(e.target.files?.[0] ?? null)}
        />
      </label>
      {promote.isError && <p role="alert">{t('auth.error')}</p>}
      <button
        type="submit"
        className="btn btn-primary btn-block"
        disabled={!folio.trim() || promote.isPending}
        aria-busy={promote.isPending}
      >
        {promote.isPending ? <Spinner size={16} /> : <ShieldAlert size={16} aria-hidden="true" />}
        {t('form.promote')}
      </button>
    </form>
  );
}
