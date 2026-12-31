import { config } from '../config';
import i18n from '../i18n';

export function legalVars(): Record<string, string> {
  const notConfigured = i18n.t('legal.notConfigured');
  return {
    APP_NAME: config.appNameFor(i18n.resolvedLanguage ?? i18n.language),
    APP_COMPANY: config.appCompany,
    LOCALITY_NAME: config.localityName,
    CONTACT_EMAIL: config.contactEmail || notConfigured,
    CONTACT_PHONE: config.contactPhone || notConfigured,
  };
}

export function substituteVars(text: string): string {
  const vars = legalVars();
  return text.replace(/\{\{(\w+)\}\}/g, (match, name: string) =>
    Object.hasOwn(vars, name) ? vars[name] : match,
  );
}
