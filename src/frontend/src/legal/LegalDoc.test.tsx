import { afterEach, describe, expect, it, vi } from 'vitest';
import { render, screen, within } from '@testing-library/react';
import { I18nextProvider } from 'react-i18next';

import { UPSTREAM_ATTRIBUTION } from '../attribution';
import i18n from '../i18n';

async function renderLegalDoc(
  docKey: 'privacy' | 'terms' | 'cookies',
  appConfig: Record<string, string> = {},
) {
  vi.resetModules();
  window.__APP_CONFIG__ = appConfig;
  const { LegalDoc } = await import('./LegalDoc');
  return render(
    <I18nextProvider i18n={i18n}>
      <LegalDoc docKey={docKey} />
    </I18nextProvider>,
  );
}

describe('LegalDoc', () => {
  afterEach(() => {
    delete window.__APP_CONFIG__;
    vi.resetModules();
  });

  it('never renders literal **** when contact details are empty', async () => {
    await i18n.changeLanguage('en');
    await renderLegalDoc('privacy', {
      VITE_APP_COMPANY: 'Civic Org',
      VITE_CONTACT_EMAIL: '',
      VITE_CONTACT_PHONE: '',
    });

    expect(document.body.textContent).not.toContain('****');
    expect(screen.getAllByText('Not configured').length).toBeGreaterThan(0);
  });

  it('omits unconfigured phone bullet when email is configured', async () => {
    await i18n.changeLanguage('en');
    await renderLegalDoc('terms', {
      VITE_APP_COMPANY: 'Civic Org',
      VITE_CONTACT_EMAIL: 'legal@civic.org',
      VITE_CONTACT_PHONE: '',
    });

    const contactHeading = screen.getByRole('heading', { name: '19. Contact' });
    const list = contactHeading.parentElement?.querySelector('ul');
    expect(list).not.toBeNull();
    expect(within(list!).getByText('legal@civic.org')).toBeInTheDocument();
    expect(within(list!).queryByText(/WhatsApp \/ Phone/i)).not.toBeInTheDocument();
  });

  it('linkifies only valid https company URLs and never nests anchors inside TOC', async () => {
    await i18n.changeLanguage('en');
    await renderLegalDoc('terms', {
      VITE_APP_COMPANY: 'Civic Org',
      VITE_APP_COMPANY_URL: 'https://civic.org',
    });

    const links = screen.getAllByRole('link', { name: 'Civic Org' });
    expect(links.length).toBeGreaterThan(0);
    for (const link of links) {
      expect(link).toHaveAttribute('href', 'https://civic.org/');
      expect(link).toHaveAttribute('target', '_blank');
      expect(link).toHaveAttribute('rel', 'noopener noreferrer');
    }

    const nestedLinks = document.querySelectorAll('a a');
    expect(nestedLinks).toHaveLength(0);
  });

  it('does not linkify unsafe company URLs', async () => {
    await i18n.changeLanguage('en');
    await renderLegalDoc('cookies', {
      VITE_APP_COMPANY: 'Civic Org',
      VITE_APP_COMPANY_URL: 'javascript:alert(1)',
    });

    expect(screen.queryByRole('link', { name: 'Civic Org' })).not.toBeInTheDocument();
  });

  it('renders upstream AGPL attribution footer links', async () => {
    await i18n.changeLanguage('en');
    await renderLegalDoc('cookies', { VITE_APP_COMPANY: 'Civic Org' });

    const repoLink = screen.getByRole('link', { name: UPSTREAM_ATTRIBUTION.projectName });
    expect(repoLink).toHaveAttribute('href', UPSTREAM_ATTRIBUTION.repoUrl);
    expect(repoLink).toHaveAttribute('rel', 'noopener noreferrer');

    const authorLink = screen.getByRole('link', { name: UPSTREAM_ATTRIBUTION.authorName });
    expect(authorLink).toHaveAttribute('href', UPSTREAM_ATTRIBUTION.authorUrl);

    const licenseLink = screen.getByRole('link', { name: UPSTREAM_ATTRIBUTION.licenseName });
    expect(licenseLink).toHaveAttribute('href', UPSTREAM_ATTRIBUTION.licenseUrl);
  });
});
