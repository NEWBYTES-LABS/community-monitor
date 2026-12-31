import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { useNavigate } from 'react-router-dom';
import { ArrowRight, CheckCircle2, Plus, ShieldAlert } from 'lucide-react';

import { apiFetch } from '../api/client';
import { useAuth } from '../auth/auth-context';
import { ConfirmModal } from '../components/ConfirmModal';
import { Modal } from '../components/Modal';
import { useModal } from '../components/modal-context';
import { PromoteForm } from '../components/PromoteForm';
import { LoadingBlock, Spinner } from '../components/Spinner';
import { CategoryIcon } from '../map/CategoryIcon';
import { invalidateMapData } from '../map/mapQueries';
import { requestNewReport } from '../map/reportLaunch';
import { severityLabel, type Category } from '../map/types';
import { formatDate } from '../utils/format';

interface OwnedReport {
  id: string;
  category: string;
  severity: string | null;
  description: string;
  status: 'SOCIAL' | 'AUTHORITY' | 'RESOLVED';
  authorityFolio: string | null;
  isPublic: boolean;
  createdAt: string;
}

export function MyReportsPage() {
  const { t, i18n } = useTranslation();
  const { user } = useAuth();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const { openModal, replaceModal, closeModal } = useModal();

  const { data: reports, isLoading } = useQuery({
    queryKey: ['my-reports'],
    queryFn: () => apiFetch<OwnedReport[]>('/reports/mine'),
    enabled: !!user,
  });
  const { data: categories } = useQuery({
    queryKey: ['categories'],
    queryFn: () => apiFetch<Category[]>('/public/categories'),
    staleTime: 300_000,
  });

  const invalidate = () => invalidateMapData(queryClient);

  const resolve = useMutation({
    mutationFn: (id: string) => apiFetch(`/reports/${id}/resolve`, { method: 'POST' }),
    onSuccess: invalidate,
  });

  const visibility = useMutation({
    mutationFn: (input: { id: string; isPublic: boolean }) =>
      apiFetch(`/reports/${input.id}/visibility`, {
        method: 'POST',
        body: JSON.stringify({ isPublic: input.isPublic }),
      }),
    onSuccess: invalidate,
  });

  if (!user) return null;

  const catName = (key: string) =>
    categories?.find((c) => c.key === key)?.names[i18n.language] ?? key;

  const openPromote = (id: string) =>
    openModal(
      <Modal title={t('form.promote')}>
        <div className="form-stack">
          <p>{t('report.promoteWarn')}</p>
          <div className="report-actions">
            <button
              type="button"
              className="btn btn-primary btn-sm"
              onClick={() =>
                replaceModal(
                  <Modal title={t('form.promote')}>
                    <PromoteForm reportId={id} />
                  </Modal>,
                )
              }
            >
              <ArrowRight size={14} aria-hidden="true" />
              {t('form.continue')}
            </button>
            <button type="button" className="btn btn-ghost btn-sm" onClick={() => closeModal()}>
              {t('form.cancel')}
            </button>
          </div>
        </div>
      </Modal>,
    );

  const openResolve = (id: string) =>
    openModal(
      <ConfirmModal
        title={t('form.resolve')}
        confirmLabel={t('form.resolve')}
        onConfirm={() => resolve.mutateAsync(id)}
      >
        <p>{t('report.resolveWarn')}</p>
      </ConfirmModal>,
    );

  let content: React.ReactNode;
  if (isLoading) {
    content = <LoadingBlock />;
  } else if (!reports?.length) {
    content = (
      <div className="empty-state">
        <p className="empty-note">{t('report.empty')}</p>
        <button
          type="button"
          className="btn btn-primary btn-sm"
          onClick={() => {
            requestNewReport();
            navigate('/');
          }}
        >
          <Plus size={15} aria-hidden="true" />
          {t('report.new')}
        </button>
      </div>
    );
  } else {
    content = (
      <ul className="report-list">
        {reports.map((r) => {
          const togglingVis = visibility.isPending && visibility.variables?.id === r.id;
          return (
            <li key={r.id} className="report-card">
              <div className="report-card-head">
                <span className="report-cat" title={catName(r.category)}>
                  <CategoryIcon category={r.category} size={20} />
                </span>
                <strong className="report-card-cat">{catName(r.category)}</strong>
                <span className={`status-badge status-${r.status}`}>
                  {t(`report.status.${r.status}`)}
                </span>
                {r.severity && (
                  <span className="severity-badge">
                    {severityLabel(categories, r.category, r.severity, i18n.language)}
                  </span>
                )}
                {r.authorityFolio && <small className="report-folio">#{r.authorityFolio}</small>}
                <time className="report-card-date">{formatDate(r.createdAt, i18n.language)}</time>
              </div>
              <p>{r.description}</p>
              <div className="report-actions">
                <div className="consent-wrap">
                  <label className="consent">
                    <input
                      type="checkbox"
                      role="switch"
                      className="switch-input"
                      checked={r.isPublic}
                      disabled={togglingVis}
                      onChange={(e) => visibility.mutate({ id: r.id, isPublic: e.target.checked })}
                    />
                    <span className="switch-track" aria-hidden="true" />
                    <span>{r.isPublic ? t('report.public') : t('report.private')}</span>
                    {togglingVis && <Spinner size={13} />}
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
                <div className="report-actions-btns">
                  {r.status === 'SOCIAL' && (
                    <button type="button" className="btn btn-sm" onClick={() => openPromote(r.id)}>
                      <ShieldAlert size={14} aria-hidden="true" />
                      {t('form.promote')}
                    </button>
                  )}
                  {r.status !== 'RESOLVED' && (
                    <button type="button" className="btn btn-sm" onClick={() => openResolve(r.id)}>
                      <CheckCircle2 size={14} aria-hidden="true" />
                      {t('form.resolve')}
                    </button>
                  )}
                </div>
              </div>
            </li>
          );
        })}
      </ul>
    );
  }

  return (
    <section className="page">
      <h2>{t('nav.myReports')}</h2>
      {content}
    </section>
  );
}
