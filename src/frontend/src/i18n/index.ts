import i18n from 'i18next';
import { initReactI18next } from 'react-i18next';
import LanguageDetector from 'i18next-browser-languagedetector';

import { config } from '../config';

import esCommon from '../locales/es/common.json';
import enCommon from '../locales/en/common.json';
import esLegal from '../locales/es/legal.json';
import enLegal from '../locales/en/legal.json';

void i18n
  .use(LanguageDetector)
  .use(initReactI18next)
  .init({
    resources: {
      es: { common: esCommon, legal: esLegal },
      en: { common: enCommon, legal: enLegal },
    },
    ns: ['common', 'legal'],
    defaultNS: 'common',
    fallbackLng: 'es',
    supportedLngs: ['es', 'en'],
    nonExplicitSupportedLngs: true,
    detection: {
      order: ['localStorage', 'cookie', 'navigator'],
      caches: ['localStorage', 'cookie'],
      lookupLocalStorage: 'cm-lang',
      lookupCookie: 'cm-lang',
    },
    interpolation: { escapeValue: false },
  });

i18n.on('languageChanged', (lng) => {
  document.documentElement.lang = lng;
  document.title = config.appNameFor(lng);
});
document.documentElement.lang = i18n.language;
document.title = config.appNameFor(i18n.language);

export default i18n;
