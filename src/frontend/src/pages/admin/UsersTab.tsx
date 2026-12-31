import { useEffect, useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';

import { apiFetch } from '../../api/client';
import { LoadingBlock } from '../../components/Spinner';
import { useModal } from '../../components/modal-context';
import { formatDate } from '../../utils/format';
import { UserModal } from './modals';
import type { AdminUser } from './types';

export function UsersTab() {
  const { t, i18n } = useTranslation();
  const { openModal } = useModal();
  const [input, setInput] = useState('');
  const [query, setQuery] = useState('');

  useEffect(() => {
    const id = setTimeout(() => setQuery(input.trim()), 250);
    return () => clearTimeout(id);
  }, [input]);

  const { data: users, isLoading } = useQuery({
    queryKey: ['admin', 'users', query],
    queryFn: () => {
      const url = query ? `/admin/users?q=${encodeURIComponent(query)}` : '/admin/users';
      return apiFetch<AdminUser[]>(url);
    },
  });

  let content: React.ReactNode;
  if (isLoading) {
    content = <LoadingBlock />;
  } else if (users?.length === 0) {
    content = <p className="empty-note">{t('admin.empty')}</p>;
  } else {
    content = (
      <div className="admin-table-wrap">
        <table className="admin-table">
          <thead>
            <tr>
              <th scope="col">{t('auth.alias')}</th>
              <th scope="col">{t('admin.detail.email')}</th>
              <th scope="col">{t('admin.detail.level')}</th>
              <th scope="col">{t('admin.detail.joined')}</th>
            </tr>
          </thead>
          <tbody>
            {users?.map((u) => (
              <tr
                key={u.id}
                tabIndex={0}
                onClick={() => openModal(<UserModal user={u} />)}
                onKeyDown={(e) => {
                  if (e.key === 'Enter' || e.key === ' ') {
                    e.preventDefault();
                    openModal(<UserModal user={u} />);
                  }
                }}
              >
                <td>
                  <strong>{u.alias}</strong> <span className="severity-badge">{u.role}</span>
                  {u.suspended && <span className="status-badge">{t('admin.suspended')}</span>}
                </td>
                <td className="admin-cell-truncate">{u.email ?? '-'}</td>
                <td>{t(`level.${u.level}`)}</td>
                <td className="admin-cell-date">{formatDate(u.createdAt, i18n.language)}</td>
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
        <input
          className="admin-search"
          type="search"
          placeholder={t('admin.searchUsers')}
          value={input}
          onChange={(e) => setInput(e.target.value)}
        />
      </div>

      {content}
    </>
  );
}
