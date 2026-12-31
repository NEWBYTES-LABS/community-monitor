import { describe, expect, it } from 'vitest';

import { applyPageSeo } from './seo';

describe('page SEO', () => {
  it('sets title, description, robots and canonical for an indexable route', () => {
    applyPageSeo({ title: 'T', description: 'D', noindex: false, canonicalPath: '/' });
    const head = document.head;
    expect(document.title).toBe('T');
    expect(head.querySelector('meta[name="description"]')?.getAttribute('content')).toBe('D');
    expect(head.querySelector('meta[name="robots"]')?.getAttribute('content')).toBe('index,follow');
    expect(head.querySelector('link[rel="canonical"]')?.getAttribute('href')).toBe(
      `${window.location.origin}/`,
    );
    expect(head.querySelector('meta[property="og:url"]')?.getAttribute('content')).toBe(
      `${window.location.origin}/`,
    );
    expect(head.querySelector('meta[property="og:title"]')?.getAttribute('content')).toBe('T');
  });

  it('marks private routes noindex', () => {
    applyPageSeo({ title: 'Private', noindex: true });
    expect(document.head.querySelector('meta[name="robots"]')?.getAttribute('content')).toBe(
      'noindex,nofollow',
    );
  });

  it('sets Spanish locale when document lang is es', () => {
    const origLang = document.documentElement.lang;
    document.documentElement.lang = 'es';
    try {
      applyPageSeo({ title: 'Título', description: 'Desc' });
      expect(
        document.head.querySelector('meta[property="og:locale"]')?.getAttribute('content'),
      ).toBe('es_MX');
    } finally {
      document.documentElement.lang = origLang;
    }
  });
});
