import { type ReactNode } from 'react';
import { useTranslation } from 'react-i18next';

import { useTheme, type ThemePreference } from '../theme/theme-context';
import { Select } from './Select';

const THEME_ICONS: Record<ThemePreference, ReactNode> = {
  light: (
    <svg className="select-icon" width="16" height="16" viewBox="0 0 16 16" aria-hidden="true">
      <circle cx="8" cy="8" r="3" fill="none" stroke="currentColor" strokeWidth="1.3" />
      <path
        d="M8 1.5v1.6M8 12.9v1.6M1.5 8h1.6M12.9 8h1.6M3.4 3.4l1.15 1.15M11.45 11.45l1.15 1.15M12.6 3.4l-1.15 1.15M4.55 11.45L3.4 12.6"
        fill="none"
        stroke="currentColor"
        strokeWidth="1.3"
        strokeLinecap="round"
      />
    </svg>
  ),
  dark: (
    <svg className="select-icon" width="16" height="16" viewBox="0 0 16 16" aria-hidden="true">
      <path
        d="M13.6 9.5A6 6 0 016.5 2.4a6 6 0 107.1 7.1z"
        fill="none"
        stroke="currentColor"
        strokeWidth="1.3"
        strokeLinejoin="round"
      />
    </svg>
  ),
  system: (
    <svg className="select-icon" width="16" height="16" viewBox="0 0 16 16" aria-hidden="true">
      <rect
        x="2"
        y="2.8"
        width="12"
        height="8.2"
        rx="1.4"
        fill="none"
        stroke="currentColor"
        strokeWidth="1.3"
      />
      <path
        d="M6 13.4h4M8 11v2.4"
        fill="none"
        stroke="currentColor"
        strokeWidth="1.3"
        strokeLinecap="round"
      />
    </svg>
  ),
};

export function ThemeToggle() {
  const { preference, setPreference } = useTheme();
  const { t } = useTranslation();

  return (
    <Select
      ariaLabel={t('theme.label')}
      icon={THEME_ICONS[preference]}
      value={preference}
      onChange={(v) => setPreference(v as ThemePreference)}
      options={[
        { value: 'light', label: t('theme.light') },
        { value: 'dark', label: t('theme.dark') },
        { value: 'system', label: t('theme.system') },
      ]}
    />
  );
}
