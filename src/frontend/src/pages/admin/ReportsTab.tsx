import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';

import { apiFetch } from '../../api/client';
import { Select } from '../../components/Select';
import { LoadingBlock } from '../../components/Spinner';
import { useModal } from '../../components/modal-context';
import { formatDate } from '../../utils/format';
import { CategoryIcon } from '../../map/CategoryIcon';
import { severityLabel, type Category } from '../../map/types';
import { ReportModal } from './modals';
import { STATUSES, type AdminReport } from './types';

export function ReportsTab() {
  const { t, i18n } = useTranslation();
  const { openModal } = useModal();
  const [statusFilter, setStatusFilter] = useState('');
  const [visFilter, setVisFilter] = useState('');
  const [catFilter, setCatFilter] = useState('');

  const { data: categories } = useQuery({
    queryKey: ['categories'],
    queryFn: () => apiFetch<Category[]>('/public/categories'),
    staleTime: 300_000,
  });

  const params = new URLSearchParams();
  if (statusFilter) params.set('status', statusFilter);
  if (visFilter) params.set('visibility', visFilter);
  if (catFilter) params.set('category', catFilter);

  const { data: reports, isLoading } = useQuery({
    queryKey: ['admin', 'reports', statusFilter, visFilter, catFilter],
    queryFn: () => apiFetch<AdminReport[]>(`/admin/reports?${params}`),
  });

  const catName = (key: string) =>
    categories?.find((c) => c.key === key)?.names[i18n.language] ?? key;

  let content: React.ReactNode;
  if (isLoading) {
    content = <LoadingBlock />;
  } else if (reports?.length === 0) {
    content = <p className="empty-note">{t('admin.empty')}</p>;
  } else {
    content = (
      <div className="admin-table-wrap">
        <table className="admin-table">
          <thead>
            <tr>
              <th scope="col">{t('admin.detail.status')}</th>
              <th scope="col">{t('form.category')}</th>
              <th scope="col">{t('form.description')}</th>
              <th scope="col">{t('admin.detail.author')}</th>
              <th scope="col">{t('admin.detail.created')}</th>
            </tr>
          </thead>
          <tbody>
            {reports?.map((r) => (
              <tr
                key={r.id}
                tabIndex={0}
                onClick={() => openModal(<ReportModal report={r} categories={categories} />)}
                onKeyDown={(e) => {
                  if (e.key === 'Enter' || e.key === ' ') {
                    e.preventDefault();
                    openModal(<ReportModal report={r} categories={categories} />);
                  }
                }}
              >
                <td>
                  <span className={`status-badge status-${r.status}`}>
                    {t(`report.status.${r.status}`)}
                  </span>
                  {r.hiddenByAdmin && <span className="status-badge">{t('admin.hidden')}</span>}
                </td>
                <td>
                  <span className="report-cat">
                    <CategoryIcon category={r.category} size={18} />
                  </span>{' '}
                  <strong>{catName(r.category)}</strong>{' '}
                  {r.severity && (
                    <span className="severity-badge">
                      {severityLabel(categories, r.category, r.severity, i18n.language)}
                    </span>
                  )}
                </td>
                <td className="admin-cell-truncate">{r.description}</td>
                <td>{r.author.alias}</td>
                <td className="admin-cell-date">{formatDate(r.createdAt, i18n.language)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    );
  }

  return (
    <>
      <div className="filter-bar">
        <Select
          ariaLabel={t('admin.detail.status')}
          value={statusFilter}
          onChange={setStatusFilter}
          options={[
            { value: '', label: t('filters.all') },
            ...STATUSES.map((s) => ({ value: s, label: t(`report.status.${s}`) })),
          ]}
        />
        <Select
          ariaLabel={t('admin.detail.visibility')}
          value={visFilter}
          onChange={setVisFilter}
          options={[
            { value: '', label: t('filters.all') },
            { value: 'public', label: t('admin.vis.public') },
            { value: 'private', label: t('admin.vis.private') },
            { value: 'hidden', label: t('admin.vis.hidden') },
          ]}
        />
        <Select
          ariaLabel={t('form.category')}
          value={catFilter}
          onChange={setCatFilter}
          options={[
            { value: '', label: t('filters.all') },
            ...(categories ?? []).map((c) => ({
              value: c.key,
              label: c.names[i18n.language] ?? c.names.es ?? c.key,
            })),
          ]}
        />
      </div>

      {content}
    </>
  );
}
