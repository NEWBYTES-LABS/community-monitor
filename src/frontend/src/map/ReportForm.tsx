import { useContext, useRef, useState, type SyntheticEvent } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { MapPin, Send } from 'lucide-react';

import { apiFetch, ApiError } from '../api/client';
import { useAuth } from '../auth/auth-context';
import { ModalIdContext, useModal } from '../components/modal-context';
import { Select } from '../components/Select';
import { Spinner } from '../components/Spinner';
import { stripImageMetadata } from '../utils/image';
import { invalidateMapData } from './mapQueries';
import { ReportAuthGate } from './ReportAuthGate';
import type { Category } from './types';

interface Props {
  categories: Category[];
  position: { lat: number; lng: number };
  onRepick: () => void;
  onSubmitted?: (reportId: string) => void;
}

const PHOTO_TYPES = ['image/jpeg', 'image/png', 'image/webp'];

function getReportErrorMessage(error: unknown, t: (key: string) => string): string {
  if (error instanceof ApiError) {
    if (error.status === 409) return t('report.duplicate');
    if (error.status === 429) return t('report.tooMany');
    if (error.message.includes('captcha_failed')) return t('auth.captcha');
  }
  return t('auth.error');
}

export function ReportForm({ categories, position, onRepick, onSubmitted }: Readonly<Props>) {
  const { t, i18n } = useTranslation();
  const { user } = useAuth();
  const queryClient = useQueryClient();
  const { closeModal } = useModal();
  const modalId = useContext(ModalIdContext);
  const [awaitingAuth, setAwaitingAuth] = useState(false);
  const [categoryKey, setCategoryKey] = useState(categories[0]?.key ?? 'water');
  const [templateKey, setTemplateKey] = useState('');
  const [severityKey, setSeverityKey] = useState('');
  const [description, setDescription] = useState('');
  const [provider, setProvider] = useState('');
  const [photo, setPhoto] = useState<File | null>(null);
  const [isPublic, setIsPublic] = useState(true);
  const reportIdRef = useRef<string | null>(null);
  const uploadedRef = useRef(false);

  const mutation = useMutation({
    mutationFn: async () => {
      if (!reportIdRef.current) {
        const report = await apiFetch<{ id: string }>('/reports', {
          method: 'POST',
          captchaAction: 'report_submit',
          body: JSON.stringify({
            categoryKey,
            lat: position.lat,
            lng: position.lng,
            description,
            provider: categoryKey === 'internet' && provider ? provider : null,
            severityKey: severityKey || null,
          }),
        });
        reportIdRef.current = report.id;
      }
      const reportId = reportIdRef.current;

      if (photo && !uploadedRef.current) {
        const clean = await stripImageMetadata(photo);
        const presign = await apiFetch<{ url: string; key: string }>(
          `/reports/${reportId}/evidence/presign`,
          {
            method: 'POST',
            body: JSON.stringify({ contentType: clean.type, kind: 'PHOTO' }),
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
          body: JSON.stringify({ key: presign.key, kind: 'PHOTO', contentType: clean.type }),
        });
        uploadedRef.current = true;
      }

      if (isPublic) {
        await apiFetch(`/reports/${reportId}/visibility`, {
          method: 'POST',
          body: JSON.stringify({ isPublic: true }),
        });
      }
      return reportId;
    },
    onSuccess: (reportId) => {
      reportIdRef.current = null;
      uploadedRef.current = false;
      void invalidateMapData(queryClient);
      closeModal(modalId ?? undefined);
      onSubmitted?.(reportId);
    },
  });

  const submit = (e: SyntheticEvent) => {
    e.preventDefault();
    if (!user) {
      setAwaitingAuth(true);
      return;
    }
    mutation.mutate();
  };

  const category = categories.find((c) => c.key === categoryKey);
  const severities = category?.severities ?? [];
  const templates = category?.templates ?? [];

  const pickTemplate = (key: string) => {
    setTemplateKey(key);
    const template = templates.find((t) => t.key === key);
    if (!template) return;
    setDescription(template.description[i18n.language] ?? template.description.es ?? '');
    if (template.severity && severities.some((s) => s.key === template.severity)) {
      setSeverityKey(template.severity);
    }
  };

  if (awaitingAuth && !user) {
    return (
      <ReportAuthGate
        onAuthenticated={() => mutation.mutate()}
        onBack={() => setAwaitingAuth(false)}
      />
    );
  }

  return (
    <form className="report-form form-stack" onSubmit={submit}>
      <div className="form-row">
        <label>
          {t('form.category')}
          <Select
            ariaLabel={t('form.category')}
            value={categoryKey}
            onChange={(key) => {
              setCategoryKey(key);
              setTemplateKey('');
              setSeverityKey('');
            }}
            options={categories.map((c) => ({
              value: c.key,
              label: c.names[i18n.language] ?? c.names.es ?? c.key,
            }))}
          />
        </label>
        {templates.length > 0 && (
          <label>
            {t('form.template')}
            <Select
              ariaLabel={t('form.template')}
              value={templateKey}
              onChange={pickTemplate}
              options={[
                { value: '', label: t('form.templateCustom') },
                ...templates.map((tp) => ({
                  value: tp.key,
                  label: tp.title[i18n.language] ?? tp.title.es ?? tp.key,
                })),
              ]}
            />
          </label>
        )}
      </div>
      <div className="form-row">
        {severities.length > 0 && (
          <label>
            {t('form.severity')}
            <Select
              ariaLabel={t('form.severity')}
              value={severityKey}
              onChange={setSeverityKey}
              options={[
                { value: '', label: t('form.severityNone') },
                ...severities.map((s) => ({
                  value: s.key,
                  label: s.names[i18n.language] ?? s.names.es ?? s.key,
                })),
              ]}
            />
          </label>
        )}
        {categoryKey === 'internet' && (
          <label>
            {t('form.provider')}
            <input value={provider} onChange={(e) => setProvider(e.target.value)} maxLength={64} />
          </label>
        )}
      </div>
      <label>
        {t('form.description')}
        <textarea
          required
          rows={4}
          maxLength={2000}
          value={description}
          onChange={(e) => setDescription(e.target.value)}
        />
      </label>
      <div className="form-row">
        <label>
          {t('form.photo')}
          <input
            type="file"
            accept={PHOTO_TYPES.join(',')}
            onChange={(e) => setPhoto(e.target.files?.[0] ?? null)}
          />
        </label>
        <div className="picked-location">
          <span>
            <MapPin
              size={13}
              style={{ verticalAlign: '-2px', marginRight: '0.25rem' }}
              aria-hidden="true"
            />
            {position.lat.toFixed(5)}, {position.lng.toFixed(5)}
          </span>
          <button type="button" className="linklike" onClick={onRepick}>
            {t('form.changeLocation')}
          </button>
        </div>
      </div>
      {mutation.isError && <p role="alert">{getReportErrorMessage(mutation.error, t)}</p>}
      <div className="form-row form-foot-row">
        <div className="consent-wrap">
          <label className="consent">
            <input
              type="checkbox"
              role="switch"
              className="switch-input"
              checked={isPublic}
              onChange={(e) => setIsPublic(e.target.checked)}
            />
            <span className="switch-track" aria-hidden="true" />
            {t('report.public')}
          </label>
          <button
            type="button"
            className="info-tip"
            data-tip={t('report.publicHint')}
            aria-label={t('report.publicHint')}
          >
            <svg
              width="14"
              height="14"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              strokeWidth="2"
              strokeLinecap="round"
              aria-hidden="true"
            >
              <circle cx="12" cy="12" r="10" />
              <path d="M12 16v-4" />
              <path d="M12 8h.01" />
            </svg>
          </button>
        </div>
        <button
          type="submit"
          className="btn btn-primary btn-block"
          disabled={mutation.isPending}
          aria-busy={mutation.isPending}
        >
          {mutation.isPending ? <Spinner size={16} /> : <Send size={16} aria-hidden="true" />}
          {t('report.new')}
        </button>
      </div>
    </form>
  );
}
