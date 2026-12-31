import { afterEach, describe, expect, it, vi } from 'vitest';

import { createReader, loadConfig, resolveConfig } from './runtimeConfig';

describe('runtime config', () => {
  afterEach(() => {
    delete window.__APP_CONFIG__;
    vi.unstubAllEnvs();
  });

  it('prefers window config over env over defaults', () => {
    const resolved = resolveConfig([
      { VITE_APP_COMPANY: 'Window Co' },
      { VITE_APP_COMPANY: 'Env Co', VITE_LOCALITY_NAME: 'Env Town' },
    ]);
    expect(resolved.appCompany).toBe('Window Co');
    expect(resolved.localityName).toBe('Env Town');
    expect(resolved.appCompanyUrl).toBe('');
  });

  it('returns neutral defaults when no source provides values', () => {
    const resolved = resolveConfig([undefined, {}]);
    expect(resolved).toEqual({
      appName: undefined,
      appCompany: 'Community Monitor',
      appCompanyUrl: '',
      appLogoUrl: '',
      localityName: 'Your City',
      contactEmail: '',
      contactPhone: '',
      currency: 'USD',
      map: {
        defaultLat: 0,
        defaultLng: 0,
        defaultZoom: 2,
        minZoom: 2,
        maxZoom: 19,
        country: '',
        bounds: { west: -180, south: -85, east: 180, north: 85 },
      },
      theme: { primaryColor: '#8c52ff', secondaryColor: '#64748b' },
      mapboxAccessToken: '',
      recaptchaSiteKey: '',
      cfBeaconToken: '',
    });
  });

  it('treats empty and whitespace strings as unset', () => {
    const resolved = resolveConfig([
      { VITE_APP_COMPANY: '', VITE_MAP_DEFAULT_ZOOM: '  ', VITE_APP_NAME: ' ' },
      { VITE_APP_COMPANY: '' },
    ]);
    expect(resolved.appCompany).toBe('Community Monitor');
    expect(resolved.map.defaultZoom).toBe(2);
    expect(resolved.appName).toBeUndefined();
  });

  it('falls through an empty window value to env', () => {
    const resolved = resolveConfig([
      { VITE_LOCALITY_NAME: '' },
      { VITE_LOCALITY_NAME: 'Saltillo' },
    ]);
    expect(resolved.localityName).toBe('Saltillo');
  });

  it('parses numbers and rejects invalid ones', () => {
    const resolved = resolveConfig([
      {
        VITE_MAP_DEFAULT_LAT: ' 19.4326 ',
        VITE_MAP_DEFAULT_LNG: '-99.1332',
        VITE_MAP_DEFAULT_ZOOM: 'abc',
        VITE_MAP_MAX_ZOOM: 'Infinity',
      },
    ]);
    expect(resolved.map.defaultLat).toBe(19.4326);
    expect(resolved.map.defaultLng).toBe(-99.1332);
    expect(resolved.map.defaultZoom).toBe(2);
    expect(resolved.map.maxZoom).toBe(19);
  });

  it('ignores non-string values', () => {
    const { raw, num } = createReader([{ VITE_MAP_MIN_ZOOM: 5, VITE_APP_NAME: null }]);
    expect(num('VITE_MAP_MIN_ZOOM', 8)).toBe(8);
    expect(raw('VITE_APP_NAME')).toBeUndefined();
  });

  it('trims string values', () => {
    const { str } = createReader([{ VITE_APP_NAME: '  Mi App  ' }]);
    expect(str('VITE_APP_NAME', 'x')).toBe('Mi App');
  });

  it('loadConfig reads window.__APP_CONFIG__ before import.meta.env', () => {
    vi.stubEnv('VITE_APP_NAME', 'From Env');
    vi.stubEnv('VITE_MAP_MIN_ZOOM', '6');
    window.__APP_CONFIG__ = { VITE_APP_NAME: 'From Window', VITE_MAP_MIN_ZOOM: '' };
    const resolved = loadConfig();
    expect(resolved.appName).toBe('From Window');
    expect(resolved.map.minZoom).toBe(6);
  });

  it('loadConfig handles undefined window', () => {
    const origWindow = globalThis.window;
    // @ts-expect-error test SSR/undefined window
    delete globalThis.window;
    try {
      const resolved = loadConfig();
      expect(resolved.appCompany).toBe('Community Monitor');
      expect(resolved.currency).toBe('USD');
      expect(resolved.map.bounds).toEqual({ west: -180, south: -85, east: 180, north: 85 });
    } finally {
      globalThis.window = origWindow;
    }
  });

  it('reads branding, contact, currency, country, and beacon fields when provided', () => {
    const resolved = resolveConfig([
      {
        VITE_APP_LOGO_URL: '/logo.png',
        VITE_CONTACT_EMAIL: 'privacy@example.org',
        VITE_CONTACT_PHONE: '+1 555 0100',
        VITE_CURRENCY: 'EUR',
        VITE_MAP_COUNTRY: 'es',
        VITE_CF_BEACON_TOKEN: 'test-token-123',
      },
    ]);
    expect(resolved.appLogoUrl).toBe('/logo.png');
    expect(resolved.contactEmail).toBe('privacy@example.org');
    expect(resolved.contactPhone).toBe('+1 555 0100');
    expect(resolved.currency).toBe('EUR');
    expect(resolved.map.country).toBe('es');
    expect(resolved.cfBeaconToken).toBe('test-token-123');
  });

  it('falls back to defaults for whitespace-only branding and contact fields', () => {
    const resolved = resolveConfig([
      {
        VITE_APP_LOGO_URL: '   ',
        VITE_CONTACT_EMAIL: '  ',
        VITE_CONTACT_PHONE: '\t',
        VITE_CURRENCY: '   ',
        VITE_MAP_COUNTRY: ' ',
      },
    ]);
    expect(resolved.appLogoUrl).toBe('');
    expect(resolved.contactEmail).toBe('');
    expect(resolved.contactPhone).toBe('');
    expect(resolved.currency).toBe('USD');
    expect(resolved.map.country).toBe('');
  });

  it('falls back to default map bounds when configured bounds are inverted or out of range', () => {
    const inverted = resolveConfig([
      {
        VITE_MAP_BOUNDS_WEST: '10',
        VITE_MAP_BOUNDS_EAST: '-10',
        VITE_MAP_BOUNDS_SOUTH: '50',
        VITE_MAP_BOUNDS_NORTH: '40',
      },
    ]);
    expect(inverted.map.bounds).toEqual({ west: -180, south: -85, east: 180, north: 85 });

    const outOfRange = resolveConfig([
      {
        VITE_MAP_BOUNDS_WEST: '-190',
        VITE_MAP_BOUNDS_EAST: '180',
        VITE_MAP_BOUNDS_SOUTH: '-95',
        VITE_MAP_BOUNDS_NORTH: '90',
      },
    ]);
    expect(outOfRange.map.bounds).toEqual({ west: -180, south: -85, east: 180, north: 85 });
  });

  it('validates zoom range and clamps defaultZoom within [minZoom, maxZoom]', () => {
    const invertedZoom = resolveConfig([
      { VITE_MAP_MIN_ZOOM: '15', VITE_MAP_MAX_ZOOM: '5', VITE_MAP_DEFAULT_ZOOM: '10' },
    ]);
    expect(invertedZoom.map.minZoom).toBe(2);
    expect(invertedZoom.map.maxZoom).toBe(19);
    expect(invertedZoom.map.defaultZoom).toBe(10);

    const clampedDefault = resolveConfig([
      { VITE_MAP_MIN_ZOOM: '10', VITE_MAP_MAX_ZOOM: '16', VITE_MAP_DEFAULT_ZOOM: '3' },
    ]);
    expect(clampedDefault.map.defaultZoom).toBe(10);
  });
});
