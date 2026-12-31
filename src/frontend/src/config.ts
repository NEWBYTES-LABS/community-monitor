import { loadConfig } from './runtimeConfig';

const resolved = loadConfig();

export const config = {
  appNameFor: (lang: string) =>
    resolved.appName ?? (lang.startsWith('es') ? 'Monitor Ciudadano' : 'Community Monitor'),
  appCompany: resolved.appCompany,
  appCompanyUrl: resolved.appCompanyUrl,
  appLogoUrl: resolved.appLogoUrl,
  localityName: resolved.localityName,
  contactEmail: resolved.contactEmail,
  contactPhone: resolved.contactPhone,
  currency: resolved.currency,
  map: resolved.map,
  theme: resolved.theme,
  mapboxAccessToken: resolved.mapboxAccessToken,
  recaptchaSiteKey: resolved.recaptchaSiteKey,
  cfBeaconToken: resolved.cfBeaconToken,
} as const;
