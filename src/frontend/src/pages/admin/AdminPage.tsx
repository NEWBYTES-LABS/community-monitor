import { useQuery } from '@tanstack/react-query';
import { Navigate, useSearchParams } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import {
  Activity,
  Ban,
  CheckCircle2,
  Clock,
  EyeOff,
  FileText,
  MessageSquare,
  ShieldAlert,
  SlidersHorizontal,
  Users,
  type LucideIcon,
} from 'lucide-react';

import { apiFetch } from '../../api/client';
import { useAuth } from '../../auth/auth-context';
import { formatNumber } from '../../utils/format';
import { ActivityTab } from './ActivityTab';
import { ReportsTab } from './ReportsTab';
import { SeveritiesTab } from './SeveritiesTab';
import { UsersTab } from './UsersTab';
import type { AdminStats } from './types';

const TABS = ['reports', 'users', 'severities', 'activity'] as const;
type Tab = (typeof TABS)[number];

const TAB_ICONS: Record<Tab, LucideIcon> = {
  reports: FileText,
  users: Users,
  severities: SlidersHorizontal,
  activity: Activity,
};

function KpiCard({
  label,
  value,
  sub,
  accent,
  icon: Icon,
}: Readonly<{
  label: string;
  value: number;
  sub?: string;
  accent?: boolean;
  icon: LucideIcon;
}>) {
  const { i18n } = useTranslation();
  return (
    <div className={`kpi-card${accent ? ' accent' : ''}`}>
      <div className="kpi-head">
        <span className="kpi-label">{label}</span>
        <Icon size={14} className="kpi-icon" aria-hidden="true" />
      </div>
      <div className="kpi-value">{formatNumber(value, i18n.language)}</div>
      {sub && <div className="kpi-sub">{sub}</div>}
    </div>
  );
}

export function AdminPage() {
  const { t, i18n } = useTranslation();
  const { user, loading } = useAuth();
  const [params, setParams] = useSearchParams();
  const tab = (TABS as readonly string[]).includes(params.get('tab') ?? '')
    ? (params.get('tab') as Tab)
    : 'reports';

  const { data: stats } = useQuery({
    queryKey: ['admin', 'stats'],
    queryFn: () => apiFetch<AdminStats>('/admin/stats'),
    enabled: user?.role === 'Admin',
    refetchInterval: 60_000,
  });

  if (loading) return null;
  if (user?.role !== 'Admin') return <Navigate to="/" replace />;

  const week = (n: number) => t('admin.kpi.last7d', { n: formatNumber(n, i18n.language) });
  const kpis: {
    label: string;
    value: number;
    sub?: string;
    accent?: boolean;
    icon: LucideIcon;
  }[] = stats
    ? [
        {
          label: t('admin.kpi.reports'),
          value: stats.reports.total,
          sub: week(stats.reports.last7d),
          accent: true,
          icon: FileText,
        },
        { label: t('admin.kpi.last24h'), value: stats.reports.last24h, icon: Clock },
        {
          label: t('admin.kpi.social'),
          value: stats.reports.byStatus.SOCIAL ?? 0,
          icon: MessageSquare,
        },
        {
          label: t('admin.kpi.authority'),
          value: stats.reports.byStatus.AUTHORITY ?? 0,
          icon: ShieldAlert,
        },
        {
          label: t('admin.kpi.resolved'),
          value: stats.reports.byStatus.RESOLVED ?? 0,
          icon: CheckCircle2,
        },
        { label: t('admin.kpi.hidden'), value: stats.reports.hidden, icon: EyeOff },
        {
          label: t('admin.kpi.users'),
          value: stats.users.total,
          sub: week(stats.users.last7d),
          accent: true,
          icon: Users,
        },
        { label: t('admin.kpi.suspended'), value: stats.users.suspended, icon: Ban },
      ]
    : [];

  return (
    <section className="page">
      <h2>{t('admin.title')}</h2>

      <div className="kpi-grid">
        {kpis.map((k) => (
          <KpiCard key={k.label} {...k} />
        ))}
      </div>

      <div className="admin-tabs" role="tablist" aria-label={t('admin.title')}>
        {TABS.map((key) => {
          const TabIcon = TAB_ICONS[key];
          return (
            <button
              key={key}
              type="button"
              role="tab"
              aria-selected={tab === key}
              className={`admin-tab${tab === key ? ' active' : ''}`}
              onClick={() => setParams({ tab: key }, { replace: true })}
            >
              <TabIcon size={15} aria-hidden="true" />
              {t(`admin.tabs.${key}`)}
            </button>
          );
        })}
      </div>

      {tab === 'reports' && <ReportsTab />}
      {tab === 'users' && <UsersTab />}
      {tab === 'severities' && <SeveritiesTab />}
      {tab === 'activity' && <ActivityTab />}
    </section>
  );
}
