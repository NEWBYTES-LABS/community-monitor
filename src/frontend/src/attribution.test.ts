import { describe, expect, it } from 'vitest';

import { safeAssetUrl, safeExternalUrl, UPSTREAM_ATTRIBUTION } from './attribution';

describe('attribution', () => {
  it('exposes upstream AGPLv3 attribution metadata', () => {
    expect(UPSTREAM_ATTRIBUTION.projectName).toBe('Community Monitor');
    expect(UPSTREAM_ATTRIBUTION.authorName).toBe('Newbytes Labs');
    expect(UPSTREAM_ATTRIBUTION.licenseName).toBe('AGPL-3.0');
    expect(safeExternalUrl(UPSTREAM_ATTRIBUTION.repoUrl)).toMatch(/^https:\/\//);
    expect(safeExternalUrl(UPSTREAM_ATTRIBUTION.authorUrl)).toMatch(/^https:\/\//);
    expect(safeExternalUrl(UPSTREAM_ATTRIBUTION.licenseUrl)).toMatch(/^https:\/\//);
  });

  it('accepts http and https external URLs', () => {
    expect(safeExternalUrl('https://example.com')).toBe('https://example.com/');
    expect(safeExternalUrl('http://example.com/path')).toBe('http://example.com/path');
    expect(safeExternalUrl('  https://example.org/about  ')).toBe('https://example.org/about');
    expect(safeExternalUrl('HTTPS://EXAMPLE.COM/page')).toBe('https://example.com/page');
  });

  it('rejects unsafe or empty external URLs', () => {
    expect(safeExternalUrl('')).toBeUndefined();
    expect(safeExternalUrl('   ')).toBeUndefined();
    expect(safeExternalUrl('javascript:alert(1)')).toBeUndefined();
    expect(safeExternalUrl('vbscript:msgbox(1)')).toBeUndefined();
    expect(safeExternalUrl('data:text/html,hi')).toBeUndefined();
    expect(safeExternalUrl('file:///etc/passwd')).toBeUndefined();
    expect(safeExternalUrl('ftp://example.com/file')).toBeUndefined();
    expect(safeExternalUrl('mailto:test@example.com')).toBeUndefined();
    expect(safeExternalUrl('/relative/path')).toBeUndefined();
    expect(safeExternalUrl('//evil.com/path')).toBeUndefined();
    expect(safeExternalUrl('not a url')).toBeUndefined();
  });

  it('accepts relative single-slash and http(s) asset URLs', () => {
    expect(safeAssetUrl('/logo.png')).toBe('/logo.png');
    expect(safeAssetUrl('  /assets/brand.svg  ')).toBe('/assets/brand.svg');
    expect(safeAssetUrl('https://cdn.example.com/logo.png')).toBe(
      'https://cdn.example.com/logo.png',
    );
    expect(safeAssetUrl('http://cdn.example.com/logo.png')).toBe('http://cdn.example.com/logo.png');
  });

  it('rejects unsafe, protocol-relative, backslash, and empty asset URLs', () => {
    expect(safeAssetUrl('')).toBeUndefined();
    expect(safeAssetUrl('   ')).toBeUndefined();
    expect(safeAssetUrl('//evil.com/logo.png')).toBeUndefined();
    expect(safeAssetUrl('/\\evil.com/logo.png')).toBeUndefined();
    expect(safeAssetUrl('/\\/evil.com')).toBeUndefined();
    expect(safeAssetUrl('logo.png')).toBeUndefined();
    expect(safeAssetUrl('javascript:alert(1)')).toBeUndefined();
    expect(safeAssetUrl('data:image/svg+xml,<svg/>')).toBeUndefined();
  });
});
