import { describe, expect, it } from 'vitest';

import { formatDate, formatNumber } from './format';

describe('Intl formatting (I18N-007)', () => {
  const iso = '2026-03-15T12:00:00Z';

  it('formats dates differently per locale', () => {
    const es = formatDate(iso, 'es');
    const en = formatDate(iso, 'en');
    expect(es).not.toBe(en);
  });

  it('formats numbers per locale', () => {
    expect(formatNumber(1234.5, 'es')).not.toBe(formatNumber(1234.5, 'en'));
  });
});
