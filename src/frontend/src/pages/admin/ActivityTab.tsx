import { useQuery } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';

import { apiFetch } from '../../api/client';
import { LoadingBlock } from '../../components/Spinner';
import { formatDate } from '../../utils/format';
import { shortId, type AdminAction } from './types';

export function ActivityTab() {
  const { t, i18n } = useTranslation();

  const { data: actions, isLoading } = useQuery({
    queryKey: ['admin', 'actions'],
    queryFn: () => apiFetch<AdminAction[]>('/admin/moderation-actions'),
  });

  if (isLoading) return <LoadingBlock />;

  return (
    <>
      {actions?.length === 0 ? (
        <p className="empty-note">{t('admin.act.empty')}</p>
      ) : (
        <ul className="admin-rows">
          {actions?.map((a) => (
            <li key={a.id} className="admin-row admin-row-static">
              <div className="admin-row-main">
                <div className="admin-row-title">
                  <span className="status-badge">{a.action}</span>
                  <strong>{a.targetType}</strong>
                  <span className="admin-row-sub">#{shortId(a.targetId)}</span>
                </div>
                <div className="admin-row-sub">
                  {a.reason ? `${a.reason} · ` : ''}
                  {t('admin.act.admin')} #{shortId(a.adminId)} ·{' '}
                  {formatDate(a.createdAt, i18n.language)}
                </div>
              </div>
            </li>
          ))}
        </ul>
      )}
    </>
  );
}
