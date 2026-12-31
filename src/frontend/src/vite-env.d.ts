/// <reference types="vite/client" />

interface ImportMetaEnv {
  readonly VITE_APP_NAME?: string;
  readonly VITE_APP_COMPANY?: string;
  readonly VITE_APP_COMPANY_URL?: string;
  readonly VITE_APP_LOGO_URL?: string;
  readonly VITE_LOCALITY_NAME?: string;
  readonly VITE_CONTACT_EMAIL?: string;
  readonly VITE_CONTACT_PHONE?: string;
  readonly VITE_CURRENCY?: string;
  readonly VITE_MAP_DEFAULT_LAT?: string;
  readonly VITE_MAP_DEFAULT_LNG?: string;
  readonly VITE_MAP_DEFAULT_ZOOM?: string;
  readonly VITE_MAP_MIN_ZOOM?: string;
  readonly VITE_MAP_MAX_ZOOM?: string;
  readonly VITE_MAP_COUNTRY?: string;
  readonly VITE_MAP_BOUNDS_WEST?: string;
  readonly VITE_MAP_BOUNDS_SOUTH?: string;
  readonly VITE_MAP_BOUNDS_EAST?: string;
  readonly VITE_MAP_BOUNDS_NORTH?: string;
  readonly VITE_THEME_PRIMARY_COLOR?: string;
  readonly VITE_THEME_SECONDARY_COLOR?: string;
  readonly VITE_MAPBOX_ACCESS_TOKEN?: string;
  readonly VITE_RECAPTCHA_SITE_KEY?: string;
  readonly VITE_CF_BEACON_TOKEN?: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}

interface Window {
  __APP_CONFIG__?: Partial<Record<string, string>>;
}
