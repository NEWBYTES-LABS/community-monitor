export const RUNTIME_CONFIG_KEYS = [
  'VITE_APP_NAME',
  'VITE_APP_COMPANY',
  'VITE_APP_COMPANY_URL',
  'VITE_APP_LOGO_URL',
  'VITE_LOCALITY_NAME',
  'VITE_CONTACT_EMAIL',
  'VITE_CONTACT_PHONE',
  'VITE_CURRENCY',
  'VITE_MAP_DEFAULT_LAT',
  'VITE_MAP_DEFAULT_LNG',
  'VITE_MAP_DEFAULT_ZOOM',
  'VITE_MAP_MIN_ZOOM',
  'VITE_MAP_MAX_ZOOM',
  'VITE_MAP_COUNTRY',
  'VITE_MAP_BOUNDS_WEST',
  'VITE_MAP_BOUNDS_SOUTH',
  'VITE_MAP_BOUNDS_EAST',
  'VITE_MAP_BOUNDS_NORTH',
  'VITE_THEME_PRIMARY_COLOR',
  'VITE_THEME_SECONDARY_COLOR',
  'VITE_MAPBOX_ACCESS_TOKEN',
  'VITE_RECAPTCHA_SITE_KEY',
  'VITE_CF_BEACON_TOKEN',
] as const;

export type RuntimeConfigKey = (typeof RUNTIME_CONFIG_KEYS)[number];
export type RuntimeConfigSource = Partial<Record<string, unknown>>;

export interface ResolvedConfig {
  appName: string | undefined;
  appCompany: string;
  appCompanyUrl: string;
  appLogoUrl: string;
  localityName: string;
  contactEmail: string;
  contactPhone: string;
  currency: string;
  map: {
    defaultLat: number;
    defaultLng: number;
    defaultZoom: number;
    minZoom: number;
    maxZoom: number;
    country: string;
    bounds: { west: number; south: number; east: number; north: number };
  };
  theme: { primaryColor: string; secondaryColor: string };
  mapboxAccessToken: string;
  recaptchaSiteKey: string;
  cfBeaconToken: string;
}

const clean = (value: unknown): string | undefined => {
  if (typeof value !== 'string') return undefined;
  const trimmed = value.trim();
  return trimmed === '' ? undefined : trimmed;
};

export function createReader(sources: ReadonlyArray<RuntimeConfigSource | undefined>) {
  const raw = (key: RuntimeConfigKey): string | undefined => {
    for (const source of sources) {
      const value = clean(source?.[key]);
      if (value !== undefined) return value;
    }
    return undefined;
  };
  const str = (key: RuntimeConfigKey, fallback: string): string => raw(key) ?? fallback;
  const num = (key: RuntimeConfigKey, fallback: number): number => {
    const value = raw(key);
    if (value === undefined) return fallback;
    const parsed = Number(value);
    return Number.isFinite(parsed) ? parsed : fallback;
  };
  return { raw, str, num };
}

const DEFAULT_BOUNDS = { west: -180, south: -85, east: 180, north: 85 } as const;
const DEFAULT_MIN_ZOOM = 2;
const DEFAULT_MAX_ZOOM = 19;
const DEFAULT_ZOOM = 2;

function resolveBounds(num: (key: RuntimeConfigKey, fallback: number) => number) {
  const west = num('VITE_MAP_BOUNDS_WEST', DEFAULT_BOUNDS.west);
  const south = num('VITE_MAP_BOUNDS_SOUTH', DEFAULT_BOUNDS.south);
  const east = num('VITE_MAP_BOUNDS_EAST', DEFAULT_BOUNDS.east);
  const north = num('VITE_MAP_BOUNDS_NORTH', DEFAULT_BOUNDS.north);
  const validLng = west >= -180 && east <= 180 && west < east;
  const validLat = south >= -90 && north <= 90 && south < north;
  if (!validLng || !validLat) {
    return { ...DEFAULT_BOUNDS };
  }
  return { west, south, east, north };
}

function resolveZoom(num: (key: RuntimeConfigKey, fallback: number) => number) {
  let minZoom = num('VITE_MAP_MIN_ZOOM', DEFAULT_MIN_ZOOM);
  let maxZoom = num('VITE_MAP_MAX_ZOOM', DEFAULT_MAX_ZOOM);
  if (minZoom < 0 || minZoom > 24 || maxZoom < 0 || maxZoom > 24 || minZoom > maxZoom) {
    minZoom = DEFAULT_MIN_ZOOM;
    maxZoom = DEFAULT_MAX_ZOOM;
  }
  const rawDefaultZoom = num('VITE_MAP_DEFAULT_ZOOM', DEFAULT_ZOOM);
  const defaultZoom =
    rawDefaultZoom < minZoom || rawDefaultZoom > maxZoom
      ? Math.min(maxZoom, Math.max(minZoom, rawDefaultZoom))
      : rawDefaultZoom;
  return { minZoom, maxZoom, defaultZoom };
}

export function resolveConfig(
  sources: ReadonlyArray<RuntimeConfigSource | undefined>,
): ResolvedConfig {
  const { raw, str, num } = createReader(sources);
  const { minZoom, maxZoom, defaultZoom } = resolveZoom(num);
  return {
    appName: raw('VITE_APP_NAME'),
    appCompany: str('VITE_APP_COMPANY', 'Community Monitor'),
    appCompanyUrl: str('VITE_APP_COMPANY_URL', ''),
    appLogoUrl: str('VITE_APP_LOGO_URL', ''),
    localityName: str('VITE_LOCALITY_NAME', 'Your City'),
    contactEmail: str('VITE_CONTACT_EMAIL', ''),
    contactPhone: str('VITE_CONTACT_PHONE', ''),
    currency: str('VITE_CURRENCY', 'USD'),
    map: {
      defaultLat: num('VITE_MAP_DEFAULT_LAT', 0),
      defaultLng: num('VITE_MAP_DEFAULT_LNG', 0),
      defaultZoom,
      minZoom,
      maxZoom,
      country: str('VITE_MAP_COUNTRY', ''),
      bounds: resolveBounds(num),
    },
    theme: {
      primaryColor: str('VITE_THEME_PRIMARY_COLOR', '#8c52ff'),
      secondaryColor: str('VITE_THEME_SECONDARY_COLOR', '#64748b'),
    },
    mapboxAccessToken: str('VITE_MAPBOX_ACCESS_TOKEN', ''),
    recaptchaSiteKey: str('VITE_RECAPTCHA_SITE_KEY', ''),
    cfBeaconToken: str('VITE_CF_BEACON_TOKEN', ''),
  };
}

export function loadConfig(): ResolvedConfig {
  const windowConfig = typeof window === 'undefined' ? undefined : window.__APP_CONFIG__;
  return resolveConfig([windowConfig, import.meta.env as RuntimeConfigSource]);
}
