import { useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { ChevronDown, Layers } from 'lucide-react';

import { formatNumber } from '../utils/format';
import { CategoryIcon } from './CategoryIcon';
import type { Category, PublicReport } from './types';

const SEVERITY_WEIGHT: Record<string, number> = { high: 3, medium: 2, low: 1 };

function weightOf(report: PublicReport) {
  return SEVERITY_WEIGHT[report.severity ?? ''] ?? 1;
}

function getTone(score: number): 'good' | 'mid' | 'bad' {
  if (score >= 70) return 'good';
  if (score >= 40) return 'mid';
  return 'bad';
}

export function MapStats({
  reports,
  categories,
  active,
  onSelect,
}: Readonly<{
  reports: PublicReport[];
  categories: Category[] | undefined;
  active: string | null;
  onSelect: (key: string | null) => void;
}>) {
  const { t, i18n } = useTranslation();
  const [collapsed, setCollapsed] = useState(false);

  const { counts, score, resolved, open } = useMemo(() => {
    const counts = new Map<string, number>();
    let total = 0;
    let resolvedWeight = 0;
    let resolved = 0;
    for (const r of reports) {
      counts.set(r.category, (counts.get(r.category) ?? 0) + 1);
      const w = weightOf(r);
      total += w;
      if (r.status === 'RESOLVED') {
        resolvedWeight += w;
        resolved += 1;
      }
    }
    return {
      counts,
      score: total === 0 ? 100 : Math.round((resolvedWeight / total) * 100),
      resolved,
      open: reports.length - resolved,
    };
  }, [reports]);

  const tone = getTone(score);
  const name = (c: Category) => c.names?.[i18n.language] ?? c.names?.es ?? c.key;

  return (
    <aside className="map-stats" aria-label={t('map.stats.title')}>
      <button
        type="button"
        className="stats-toggle"
        onClick={() => setCollapsed((v) => !v)}
        aria-expanded={!collapsed}
      >
        <span className="stats-toggle-title">
          <Layers size={15} className="stats-toggle-icon" aria-hidden="true" />
          <span>{t('map.stats.title')}</span>
          {active && <span className="stats-filter-dot" aria-hidden="true" />}
        </span>
        <span className="stats-toggle-meta">
          <span className="stats-total">{formatNumber(reports.length, i18n.language)}</span>
          <ChevronDown
            size={15}
            className={`select-chevron${!collapsed ? ' up' : ''}`}
            aria-hidden="true"
          />
        </span>
      </button>
      {!collapsed && (
        <div className="stats-body">
          <div className="wellness">
            <div className="wellness-head">
              <span>{t('map.stats.wellness')}</span>
              <strong>{score}%</strong>
            </div>
            <div className="wellness-bar" aria-hidden="true">
              <div className={`wellness-fill ${tone}`} style={{ width: `${score}%` }} />
            </div>
            <div className="stats-summary">
              <span className="stats-summary-item">
                <span className="status-dot status-dot-open" aria-hidden="true" />
                {t('map.zone.open', { count: open })}
              </span>
              <span className="stats-summary-item">
                <span className="status-dot status-dot-resolved" aria-hidden="true" />
                {t('map.stats.resolved', { count: resolved })}
              </span>
            </div>
          </div>
          <ul className="stats-rows">
            {(categories ?? [...counts.keys()].map((key) => ({ key }) as Category)).map((c) => (
              <li key={c.key}>
                <button
                  type="button"
                  className={`stats-row${active === c.key ? ' active' : ''}`}
                  onClick={() => onSelect(active === c.key ? null : c.key)}
                >
                  <CategoryIcon category={c.key} size={20} />
                  <span className="stats-name">{name(c)}</span>
                  <span className="stats-count">
                    {formatNumber(counts.get(c.key) ?? 0, i18n.language)}
                  </span>
                </button>
              </li>
            ))}
          </ul>
        </div>
      )}
    </aside>
  );
}
