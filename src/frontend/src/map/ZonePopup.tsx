import { useTranslation } from 'react-i18next';
import { Popup } from 'react-map-gl/mapbox';
import { MapPin } from 'lucide-react';

import { formatNumber } from '../utils/format';
import { CategoryIcon } from './CategoryIcon';
import type { Category, ZoneFeature } from './types';

export function ZonePopup({
  zone,
  categories,
  position,
  onClose,
}: Readonly<{
  zone: ZoneFeature;
  categories: Category[] | undefined;
  position: { lat: number; lng: number };
  onClose: () => void;
}>) {
  const { t, i18n } = useTranslation();

  const issues = Object.entries(zone.byCategory).sort((a, b) => b[1] - a[1]);

  return (
    <Popup
      longitude={position.lng}
      latitude={position.lat}
      onClose={onClose}
      closeOnClick={false}
      anchor="bottom"
      offset={12}
      maxWidth="19rem"
      className="report-popup"
    >
      <div className="popup-head">
        <MapPin size={16} className="popup-head-icon" aria-hidden="true" />
        <strong>{zone.name}</strong>
      </div>
      <div className="zone-summary">
        <span>{t('map.zone.reports', { count: zone.count })}</span>
        <span>
          <span className="status-dot status-dot-open" aria-hidden="true" />
          {t('map.zone.open', { count: zone.openCount })}
        </span>
        <span>
          <span className="status-dot status-dot-resolved" aria-hidden="true" />
          {t('map.zone.resolved', { count: zone.resolvedCount })}
        </span>
      </div>
      <ul className="zone-issues">
        {issues.map(([key, count]) => {
          const category = categories?.find((c) => c.key === key);
          const name = category ? (category.names[i18n.language] ?? category.names.es ?? key) : key;
          return (
            <li key={key}>
              <CategoryIcon category={key} size={18} />
              <span className="zone-issue-name">{name}</span>
              <span className="zone-issue-count">{formatNumber(count, i18n.language)}</span>
            </li>
          );
        })}
      </ul>
    </Popup>
  );
}
