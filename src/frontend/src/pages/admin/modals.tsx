import { useState } from 'react';
import { useMutation } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { Ban, Check, Eye, EyeOff, Save, UserCheck } from 'lucide-react';

import { apiFetch } from '../../api/client';
import { Modal } from '../../components/Modal';
import { Select } from '../../components/Select';
import { useModal } from '../../components/modal-context';
import { Spinner } from '../../components/Spinner';
import { formatDate } from '../../utils/format';
import { severityLabel, type Category } from '../../map/types';
import { useInvalidateAdmin } from './hooks';
import { STATUSES, type AdminReport, type AdminUser, type SeverityDraft } from './types';

function ErrorNote({ show }: { show: boolean }) {
  const { t } = useTranslation();
  return show ? <p role="alert">{t('auth.error')}</p> : null;
}

export function ReportModal({
  report,
  categories,
}: Readonly<{
  report: AdminReport;
  categories: Category[] | undefined;
}>) {
  const { t, i18n } = useTranslation();
  const { closeModal } = useModal();
  const invalidate = useInvalidateAdmin();
  const [status, setStatus] = useState(report.status);
  const [folio, setFolio] = useState(report.authorityFolio ?? '');
  const [statusReason, setStatusReason] = useState('');
  const [visReason, setVisReason] = useState('');

  const setStatusMutation = useMutation({
    mutationFn: () =>
      apiFetch(`/admin/reports/${report.id}/status`, {
        method: 'POST',
        body: JSON.stringify({
          status,
          authorityFolio: folio.trim() || null,
          reason: statusReason.trim() || null,
        }),
      }),
    onSuccess: () => {
      void invalidate();
      closeModal();
    },
  });
  const hideMutation = useMutation({
    mutationFn: (hidden: boolean) =>
      apiFetch(`/admin/reports/${report.id}/visibility`, {
        method: 'POST',
        body: JSON.stringify({ hidden, reason: visReason.trim() || null }),
      }),
    onSuccess: () => {
      void invalidate();
      closeModal();
    },
  });

  const categoryName = (key: string) =>
    categories?.find((c) => c.key === key)?.names[i18n.language] ??
    categories?.find((c) => c.key === key)?.names.es ??
    key;

  return (
    <Modal title={categoryName(report.category)} wide>
      <div className="modal-meta">
        <span className={`status-badge status-${report.status}`}>
          {t(`report.status.${report.status}`)}
        </span>
        {report.severity && (
          <span className={`severity-badge sev-${report.severity}`}>
            {severityLabel(categories, report.category, report.severity, i18n.language)}
          </span>
        )}
        {report.hiddenByAdmin && <span className="status-badge">{t('admin.hidden')}</span>}
        {!report.isPublic && <span className="severity-badge">{t('admin.detail.private')}</span>}
      </div>

      <p>{report.description}</p>

      <dl className="detail-list">
        <dt>{t('admin.detail.author')}</dt>
        <dd>
          {report.author.alias} · {t(`level.${report.author.level}`)}
        </dd>
        <dt>{t('admin.detail.created')}</dt>
        <dd>{formatDate(report.createdAt, i18n.language)}</dd>
        {report.authorityFolio && (
          <>
            <dt>{t('admin.detail.folio')}</dt>
            <dd>{report.authorityFolio}</dd>
          </>
        )}
        {report.provider && (
          <>
            <dt>{t('form.provider')}</dt>
            <dd>{report.provider}</dd>
          </>
        )}
        <dt>{t('admin.detail.visibility')}</dt>
        <dd>{report.isPublic ? t('admin.detail.public') : t('admin.detail.private')}</dd>
      </dl>

      <section className="modal-section">
        <h4>{t('admin.changeStatus')}</h4>
        <div className="form-stack">
          <Select
            ariaLabel={t('admin.detail.status')}
            value={status}
            onChange={(v) => setStatus(v as AdminReport['status'])}
            options={STATUSES.map((s) => ({ value: s, label: t(`report.status.${s}`) }))}
          />
          {status === 'AUTHORITY' && (
            <input
              required
              maxLength={64}
              placeholder={t('form.authorityFolio')}
              value={folio}
              onChange={(e) => setFolio(e.target.value)}
            />
          )}
          <input
            maxLength={500}
            placeholder={t('admin.reason')}
            value={statusReason}
            onChange={(e) => setStatusReason(e.target.value)}
          />
          <ErrorNote show={setStatusMutation.isError} />
          <button
            type="button"
            className="btn btn-primary btn-sm"
            disabled={
              setStatusMutation.isPending ||
              status === report.status ||
              (status === 'AUTHORITY' && !folio.trim())
            }
            aria-busy={setStatusMutation.isPending}
            onClick={() => setStatusMutation.mutate()}
          >
            {setStatusMutation.isPending ? (
              <Spinner size={14} />
            ) : (
              <Check size={14} aria-hidden="true" />
            )}
            {t('admin.apply')}
          </button>
        </div>
      </section>

      <section className="modal-section">
        <h4>{t('admin.visibilityAction')}</h4>
        <div className="form-stack">
          <input
            maxLength={500}
            placeholder={t('admin.reason')}
            value={visReason}
            onChange={(e) => setVisReason(e.target.value)}
          />
          <ErrorNote show={hideMutation.isError} />
          {(() => {
            let hideIcon: React.ReactNode;
            if (hideMutation.isPending) {
              hideIcon = <Spinner size={14} />;
            } else if (report.hiddenByAdmin) {
              hideIcon = <Eye size={14} aria-hidden="true" />;
            } else {
              hideIcon = <EyeOff size={14} aria-hidden="true" />;
            }
            return (
              <button
                type="button"
                className="btn btn-sm"
                disabled={hideMutation.isPending}
                aria-busy={hideMutation.isPending}
                onClick={() => hideMutation.mutate(!report.hiddenByAdmin)}
              >
                {hideIcon}
                {report.hiddenByAdmin ? t('admin.unhide') : t('admin.hide')}
              </button>
            );
          })()}
        </div>
      </section>
    </Modal>
  );
}

export function UserModal({ user }: Readonly<{ user: AdminUser }>) {
  const { t, i18n } = useTranslation();
  const { closeModal } = useModal();
  const invalidate = useInvalidateAdmin();
  const [reason, setReason] = useState('');

  const suspend = useMutation({
    mutationFn: (suspended: boolean) =>
      apiFetch(`/admin/users/${user.id}/suspend`, {
        method: 'POST',
        body: JSON.stringify({ suspended, reason: reason.trim() || null }),
      }),
    onSuccess: () => {
      void invalidate();
      closeModal();
    },
  });

  const isAdmin = user.role === 'Admin';

  return (
    <Modal title={user.alias}>
      <div className="modal-meta">
        <span className="status-badge">{user.role}</span>
        {user.suspended && <span className="status-badge">{t('admin.suspended')}</span>}
      </div>
      <dl className="detail-list">
        {user.email && (
          <>
            <dt>{t('admin.detail.email')}</dt>
            <dd>{user.email}</dd>
          </>
        )}
        <dt>{t('admin.detail.level')}</dt>
        <dd>{t(`level.${user.level}`)}</dd>
        <dt>{t('admin.detail.joined')}</dt>
        <dd>{formatDate(user.createdAt, i18n.language)}</dd>
      </dl>

      <section className="modal-section">
        <h4>{user.suspended ? t('admin.reactivateUser') : t('admin.suspendUser')}</h4>
        <div className="form-stack">
          {!user.suspended && !isAdmin && <p className="empty-note">{t('admin.suspendNote')}</p>}
          <input
            maxLength={500}
            placeholder={t('admin.reason')}
            value={reason}
            onChange={(e) => setReason(e.target.value)}
            disabled={isAdmin}
          />
          <ErrorNote show={suspend.isError} />
          {(() => {
            let suspendIcon: React.ReactNode;
            if (suspend.isPending) {
              suspendIcon = <Spinner size={14} />;
            } else if (user.suspended) {
              suspendIcon = <UserCheck size={14} aria-hidden="true" />;
            } else {
              suspendIcon = <Ban size={14} aria-hidden="true" />;
            }
            return (
              <button
                type="button"
                className="btn btn-sm"
                disabled={isAdmin || suspend.isPending}
                aria-busy={suspend.isPending}
                onClick={() => suspend.mutate(!user.suspended)}
              >
                {suspendIcon}
                {user.suspended ? t('admin.reactivate') : t('admin.suspend')}
              </button>
            );
          })()}
        </div>
      </section>
    </Modal>
  );
}

export function SeverityModal({
  draft,
  categories,
}: Readonly<{
  draft: SeverityDraft;
  categories: Category[] | undefined;
}>) {
  const { t, i18n } = useTranslation();
  const { closeModal } = useModal();
  const invalidate = useInvalidateAdmin();
  const [form, setForm] = useState(draft);

  const save = useMutation({
    mutationFn: () =>
      apiFetch(form.id === null ? '/admin/severities' : `/admin/severities/${form.id}`, {
        method: form.id === null ? 'POST' : 'PUT',
        body: JSON.stringify({
          categoryKey: form.categoryKey,
          key: form.key,
          nameEs: form.nameEs,
          nameEn: form.nameEn,
          sortOrder: form.sortOrder,
        }),
      }),
    onSuccess: () => {
      void invalidate();
      closeModal();
    },
  });

  return (
    <Modal title={form.id === null ? t('admin.sev.add') : t('admin.sev.edit')}>
      <form
        className="form-stack"
        onSubmit={(e) => {
          e.preventDefault();
          save.mutate();
        }}
      >
        <label>
          {t('form.category')}
          <Select
            ariaLabel={t('form.category')}
            value={form.categoryKey}
            onChange={(categoryKey) => setForm({ ...form, categoryKey })}
            options={(categories ?? []).map((c) => ({
              value: c.key,
              label: c.names[i18n.language] ?? c.names.es ?? c.key,
            }))}
          />
        </label>
        <label>
          {t('admin.sev.key')}
          <input
            required
            maxLength={32}
            pattern="[a-z0-9_\-]+"
            value={form.key}
            onChange={(e) => setForm({ ...form, key: e.target.value })}
          />
        </label>
        <label>
          {t('admin.sev.nameEs')}
          <input
            required
            maxLength={64}
            value={form.nameEs}
            onChange={(e) => setForm({ ...form, nameEs: e.target.value })}
          />
        </label>
        <label>
          {t('admin.sev.nameEn')}
          <input
            required
            maxLength={64}
            value={form.nameEn}
            onChange={(e) => setForm({ ...form, nameEn: e.target.value })}
          />
        </label>
        <label>
          {t('admin.sev.sort')}
          <input
            type="number"
            min={0}
            max={999}
            value={form.sortOrder}
            onChange={(e) => setForm({ ...form, sortOrder: Number(e.target.value) })}
          />
        </label>
        <ErrorNote show={save.isError} />
        <div className="report-actions">
          <button
            type="submit"
            className="btn btn-primary btn-sm"
            disabled={save.isPending}
            aria-busy={save.isPending}
          >
            {save.isPending ? <Spinner size={14} /> : <Save size={14} aria-hidden="true" />}
            {t('admin.sev.save')}
          </button>
          <button
            type="button"
            className="btn btn-ghost btn-sm"
            disabled={save.isPending}
            onClick={() => closeModal()}
          >
            {t('form.cancel')}
          </button>
        </div>
      </form>
    </Modal>
  );
}
