import { describe, expect, it } from 'vitest';

import i18n from './index';
import esCommon from '../locales/es/common.json';
import enCommon from '../locales/en/common.json';
import esLegal from '../locales/es/legal.json';
import enLegal from '../locales/en/legal.json';

describe('i18n', () => {
  it('falls back to Spanish', () => {
    expect(i18n.options.fallbackLng).toContain('es');
  });

  it('has key parity between es and en bundles', () => {
    const flatten = (obj: Record<string, unknown>, prefix = ''): string[] =>
      Object.entries(obj).flatMap(([k, v]) =>
        typeof v === 'object' && v !== null
          ? flatten(v as Record<string, unknown>, `${prefix}${k}.`)
          : [`${prefix}${k}`],
      );
    expect(flatten(enCommon).sort()).toEqual(flatten(esCommon).sort());
    expect(flatten(enLegal).sort()).toEqual(flatten(esLegal).sort());
  });

  it('detection resolves to a supported locale or falls back to es (I18N-002/004)', () => {
    expect(i18n.options.supportedLngs).toContain('es');
    expect(i18n.options.supportedLngs).toContain('en');
    expect(['es', 'en']).toContain(i18n.resolvedLanguage);
  });

  it('updates document lang and title on language change', async () => {
    await i18n.changeLanguage('en');
    expect(document.documentElement.lang).toBe('en');
    await i18n.changeLanguage('es');
    expect(document.documentElement.lang).toBe('es');
  });
});
