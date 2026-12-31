import { useQuery } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { Plus, Trash2 } from 'lucide-react';

import { apiFetch } from '../../api/client';
import { ConfirmModal } from '../../components/ConfirmModal';
import { LoadingBlock } from '../../components/Spinner';
import { useModal } from '../../components/modal-context';
import { CategoryIcon } from '../../map/CategoryIcon';
import type { Category } from '../../map/types';
import { useInvalidateAdmin } from './hooks';
import { SeverityModal } from './modals';
import { EMPTY_DRAFT, type AdminSeverity } from './types';

export function SeveritiesTab() {
  const { t, i18n } = useTranslation();
  const { openModal } = useModal();
  const invalidate = useInvalidateAdmin();

  const { data: categories } = useQuery({
    queryKey: ['categories'],
    queryFn: () => apiFetch<Category[]>('/public/categories'),
    staleTime: 300_000,
  });
  const { data: severities, isLoading } = useQuery({
    queryKey: ['admin', 'severities'],
    queryFn: () => apiFetch<AdminSeverity[]>('/admin/severities'),
  });

  const openConfirmDelete = (s: AdminSeverity) =>
    openModal(
      <ConfirmModal
        title={t('admin.sev.delete')}
        confirmLabel={t('admin.sev.delete')}
        onConfirm={async () => {
          await apiFetch(`/admin/severities/${s.id}`, { method: 'DELETE' });
          await invalidate();
        }}
      >
        <p>{t('admin.sev.confirmDelete', { key: s.key })}</p>
      </ConfirmModal>,
    );

  return (
    <>
      <div className="filter-bar">
        <button
          type="button"
          className="btn btn-primary btn-sm"
          onClick={() =>
            openModal(
              <SeverityModal
                draft={{ ...EMPTY_DRAFT, categoryKey: categories?.[0]?.key ?? '' }}
                categories={categories}
              />,
            )
          }
        >
          <Plus size={15} aria-hidden="true" />
          {t('admin.sev.add')}
        </button>
      </div>

      {isLoading ? (
        <LoadingBlock />
      ) : (
        <ul className="admin-rows">
          {severities?.map((s) => (
            <li key={s.id} className="admin-row-item">
              <button
                type="button"
                className="admin-row"
                onClick={() =>
                  openModal(
                    <SeverityModal
                      draft={{
                        id: s.id,
                        categoryKey: s.category,
                        key: s.key,
                        nameEs: s.names.es ?? '',
                        nameEn: s.names.en ?? '',
                        sortOrder: s.sortOrder,
                      }}
                      categories={categories}
                    />,
                  )
                }
              >
                <CategoryIcon category={s.category} size={20} />
                <div className="admin-row-main">
                  <div className="admin-row-title">
                    <strong>{s.key}</strong>
                    <span className="severity-badge">{s.category}</span>
                  </div>
                  <div className="admin-row-sub">
                    {s.names[i18n.language] ?? s.names.es} · {s.names.es} · {s.names.en} · #
                    {s.sortOrder}
                  </div>
                </div>
              </button>
              <button
                type="button"
                className="icon-btn"
                aria-label={t('admin.sev.delete')}
                onClick={() => openConfirmDelete(s)}
              >
                <Trash2 size={15} aria-hidden="true" />
              </button>
            </li>
          ))}
        </ul>
      )}
    </>
  );
}
