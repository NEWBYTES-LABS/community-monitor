import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { Popup } from 'react-map-gl/mapbox';
import { ThumbsDown, ThumbsUp } from 'lucide-react';

import { apiFetch } from '../api/client';
import { useAuth } from '../auth/auth-context';
import { Spinner } from '../components/Spinner';
import { useAppModals } from '../components/useAppModals';
import { formatDate, formatNumber } from '../utils/format';
import { CategoryIcon } from './CategoryIcon';
import { invalidateMapData } from './mapQueries';
import { severityLabel, type Category, type PublicReport } from './types';

type Vote = 'CONFIRM' | 'DENY';

interface MyVote {
  reportId: string;
  vote: Vote;
}

export function ReportPopup({
  report,
  categories,
  onClose,
}: Readonly<{
  report: PublicReport;
  categories: Category[] | undefined;
  onClose: () => void;
}>) {
  const { t, i18n } = useTranslation();
  const { user } = useAuth();
  const { openLogin } = useAppModals();
  const queryClient = useQueryClient();

  const { data: myVotes } = useQuery({
    queryKey: ['my-votes'],
    queryFn: () => apiFetch<MyVote[]>('/reports/votes/mine'),
    enabled: !!user,
  });
  const { data: mine } = useQuery({
    queryKey: ['my-reports'],
    queryFn: () => apiFetch<{ id: string }[]>('/reports/mine'),
    enabled: !!user,
  });

  const myVote = myVotes?.find((v) => v.reportId === report.id)?.vote ?? null;
  const isMine = !!mine?.some((r) => r.id === report.id);

  const vote = useMutation({
    mutationFn: (v: Vote) =>
      myVote === v
        ? apiFetch(`/reports/${report.id}/vote`, { method: 'DELETE' })
        : apiFetch(`/reports/${report.id}/vote`, {
            method: 'POST',
            body: JSON.stringify({ vote: v }),
          }),
    onSuccess: () => {
      void invalidateMapData(queryClient);
    },
  });

  const cast = (v: Vote) => {
    if (!user) {
      openLogin();
      return;
    }
    vote.mutate(v);
  };

  const category = categories?.find((c) => c.key === report.category);
  const categoryName = category
    ? (category.names[i18n.language] ?? category.names.es ?? category.key)
    : report.category;
  const severity = severityLabel(categories, report.category, report.severity, i18n.language);
  const confirming = vote.isPending && vote.variables === 'CONFIRM';
  const denying = vote.isPending && vote.variables === 'DENY';

  return (
    <Popup
      longitude={report.lng}
      latitude={report.lat}
      onClose={onClose}
      closeOnClick={false}
      anchor="bottom"
      offset={28}
      maxWidth="19rem"
      className="report-popup"
    >
      <div className="popup-head">
        <CategoryIcon category={report.category} size={22} />
        <strong>{categoryName}</strong>
      </div>
      <div className="popup-badges">
        <span className={`status-badge status-${report.status}`}>
          {t(`report.status.${report.status}`)}
        </span>
        {severity && <span className={`severity-badge sev-${report.severity}`}>{severity}</span>}
      </div>
      <p className="popup-desc">{report.description}</p>
      <small className="popup-meta">
        {t('report.since')} {formatDate(report.createdAt, i18n.language)}
        {report.provider ? ` · ${report.provider}` : ''}
        {report.updatedAt !== report.createdAt && (
          <>
            <br />
            {t('report.updated')} {formatDate(report.updatedAt, i18n.language)}
          </>
        )}
      </small>
      {!isMine && (
        <div className="popup-votes">
          <button
            type="button"
            className={`btn btn-sm vote-btn${myVote === 'CONFIRM' ? ' voted' : ''}`}
            disabled={vote.isPending}
            aria-busy={confirming}
            onClick={() => cast('CONFIRM')}
          >
            {confirming ? <Spinner size={13} /> : <ThumbsUp size={13} aria-hidden="true" />}
            <span>{t('report.confirm')}</span>
            <span className="vote-count">{formatNumber(report.confirms, i18n.language)}</span>
          </button>
          <button
            type="button"
            className={`btn btn-sm vote-btn deny${myVote === 'DENY' ? ' voted' : ''}`}
            disabled={vote.isPending}
            aria-busy={denying}
            onClick={() => cast('DENY')}
          >
            {denying ? <Spinner size={13} /> : <ThumbsDown size={13} aria-hidden="true" />}
            <span>{t('report.deny')}</span>
            <span className="vote-count">{formatNumber(report.denies, i18n.language)}</span>
          </button>
        </div>
      )}
    </Popup>
  );
}
