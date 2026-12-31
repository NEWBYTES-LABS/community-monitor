import { useTranslation } from 'react-i18next';

import { Select } from './Select';

const LANGUAGES = ['es', 'en'] as const;

export function LanguageSwitcher() {
  const { i18n, t } = useTranslation();

  const base = (i18n.resolvedLanguage ?? i18n.language ?? '').split('-')[0];
  const lang = LANGUAGES.find((l) => l === base) ?? 'es';

  return (
    <Select
      ariaLabel={t('language.label')}
      icon={
        <svg className="select-icon" width="16" height="16" viewBox="0 0 16 16" aria-hidden="true">
          <circle cx="8" cy="8" r="6.4" fill="none" stroke="currentColor" strokeWidth="1.3" />
          <path
            d="M1.6 8h12.8M8 1.6c-1.75 1.75-2.6 3.95-2.6 6.4s.85 4.65 2.6 6.4c1.75-1.75 2.6-3.95 2.6-6.4S9.75 3.35 8 1.6z"
            fill="none"
            stroke="currentColor"
            strokeWidth="1.3"
          />
        </svg>
      }
      value={lang}
      onChange={(lng) => void i18n.changeLanguage(lng)}
      options={LANGUAGES.map((lng) => ({ value: lng, label: t(`language.${lng}`) }))}
    />
  );
}
