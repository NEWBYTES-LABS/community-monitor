import { afterEach, describe, expect, it, vi } from 'vitest';

import enLegal from '../locales/en/legal.json';
import esLegal from '../locales/es/legal.json';
import { config } from '../config';
import i18n from '../i18n';
import { legalVars, substituteVars } from './substituteVars';

function extractPlaceholders(value: unknown, out = new Set<string>()): Set<string> {
  if (typeof value === 'string') {
    for (const match of value.matchAll(/\{\{(\w+)\}\}/g)) {
      out.add(match[1]);
    }
  } else if (Array.isArray(value)) {
    for (const item of value) extractPlaceholders(item, out);
  } else if (value && typeof value === 'object') {
    for (const entry of Object.values(value)) extractPlaceholders(entry, out);
  }
  return out;
}

describe('legal env substitution (CFG-003)', () => {
  afterEach(() => {
    delete window.__APP_CONFIG__;
    vi.resetModules();
  });

  it('uses localized fallback for unconfigured contact email and phone', () => {
    const out = substituteVars('{{CONTACT_EMAIL}} | {{CONTACT_PHONE}}');
    const fallback = i18n.t('legal.notConfigured');
    expect(out).toBe(`${fallback} | ${fallback}`);
  });

  it('substitutes distinct non-empty contact email and phone values', async () => {
    vi.resetModules();
    window.__APP_CONFIG__ = {
      VITE_CONTACT_EMAIL: 'privacy@example.org',
      VITE_CONTACT_PHONE: '+1 555 0100',
    };
    const mod = await import('./substituteVars');
    expect(mod.substituteVars('Email: {{CONTACT_EMAIL}} / Phone: {{CONTACT_PHONE}}')).toBe(
      'Email: privacy@example.org / Phone: +1 555 0100',
    );
  });

  it('replaces repeated placeholders in the same string', () => {
    const name = config.appNameFor(i18n.resolvedLanguage ?? i18n.language);
    expect(substituteVars('{{APP_NAME}} and {{APP_NAME}}')).toBe(`${name} and ${name}`);
  });

  it('leaves unknown and prototype placeholders untouched', () => {
    expect(substituteVars('{{UNKNOWN}} {{constructor}} {{toString}}')).toBe(
      '{{UNKNOWN}} {{constructor}} {{toString}}',
    );
  });

  it('falls back to i18n.language when resolvedLanguage is undefined', () => {
    const orig = i18n.resolvedLanguage;
    Object.defineProperty(i18n, 'resolvedLanguage', { value: undefined, configurable: true });
    try {
      const out = substituteVars('{{APP_NAME}}');
      expect(out).toBe(config.appNameFor(i18n.language));
    } finally {
      Object.defineProperty(i18n, 'resolvedLanguage', { value: orig, configurable: true });
    }
  });

  it('provides values for every placeholder used in en and es legal bundles', () => {
    const known = Object.keys(legalVars());
    const used = new Set<string>([
      ...extractPlaceholders(enLegal),
      ...extractPlaceholders(esLegal),
    ]);
    for (const key of used) {
      expect(known).toContain(key);
    }
  });
});
