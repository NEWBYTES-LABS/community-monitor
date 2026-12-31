import { afterEach, describe, expect, it } from 'vitest';

import { initCloudflareBeacon } from './beacon';

describe('initCloudflareBeacon', () => {
  afterEach(() => {
    document.querySelectorAll('script[src*="cloudflareinsights"]').forEach((el) => el.remove());
  });

  it('returns null and does not inject script if token is empty', () => {
    const el = initCloudflareBeacon('', true);
    expect(el).toBeNull();
    expect(document.querySelector('script[src*="cloudflareinsights"]')).toBeNull();
  });

  it('returns null and does not inject script if token is undefined', () => {
    const el = initCloudflareBeacon(undefined, true);
    expect(el).toBeNull();
    expect(document.querySelector('script[src*="cloudflareinsights"]')).toBeNull();
  });

  it('returns null and does not inject script if not production', () => {
    const el = initCloudflareBeacon('test-token', false);
    expect(el).toBeNull();
    expect(document.querySelector('script[src*="cloudflareinsights"]')).toBeNull();
  });

  it('defaults to import.meta.env.PROD which is false in test environment', () => {
    const el = initCloudflareBeacon('test-token');
    expect(el).toBeNull();
    expect(document.querySelector('script[src*="cloudflareinsights"]')).toBeNull();
  });

  it('injects deferred script with token data when in production and token is provided', () => {
    const el = initCloudflareBeacon('my-cf-token', true);
    expect(el).not.toBeNull();
    expect(el?.defer).toBe(true);
    expect(el?.src).toBe('https://static.cloudflareinsights.com/beacon.min.js');
    expect(el?.dataset.cfBeacon).toBe(JSON.stringify({ token: 'my-cf-token' }));

    const injected = document.head.querySelector<HTMLScriptElement>(
      'script[src*="cloudflareinsights"]',
    );
    expect(injected).toBe(el);
  });
});
