export interface PageSeo {
  title: string;
  description?: string;
  noindex?: boolean;
  canonicalPath?: string;
}

function setMeta(attr: 'name' | 'property', key: string, content: string) {
  let el = document.head.querySelector<HTMLMetaElement>(`meta[${attr}="${key}"]`);
  if (!el) {
    el = document.createElement('meta');
    el.setAttribute(attr, key);
    document.head.appendChild(el);
  }
  el.content = content;
}

function setCanonical(href: string) {
  let el = document.head.querySelector<HTMLLinkElement>('link[rel="canonical"]');
  if (!el) {
    el = document.createElement('link');
    el.rel = 'canonical';
    document.head.appendChild(el);
  }
  el.href = href;
}

export function applyPageSeo({ title, description, noindex, canonicalPath }: PageSeo) {
  const origin = window.location.origin;
  const path = canonicalPath ?? window.location.pathname;
  const locale = document.documentElement.lang.startsWith('en') ? 'en_US' : 'es_MX';

  document.title = title;
  setMeta('name', 'robots', noindex ? 'noindex,nofollow' : 'index,follow');
  setMeta('property', 'og:title', title);
  setMeta('name', 'twitter:title', title);
  setMeta('property', 'og:url', origin + path);
  setMeta('property', 'og:locale', locale);
  setMeta('property', 'og:image', `${origin}/icons/icon-512.png`);
  setMeta('name', 'twitter:image', `${origin}/icons/icon-512.png`);
  if (description) {
    setMeta('name', 'description', description);
    setMeta('property', 'og:description', description);
    setMeta('name', 'twitter:description', description);
  }
  setCanonical(origin + path);
}
