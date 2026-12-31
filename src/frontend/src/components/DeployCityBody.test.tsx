import { describe, expect, it } from 'vitest';
import { render, screen } from '@testing-library/react';
import { I18nextProvider } from 'react-i18next';

import { UPSTREAM_ATTRIBUTION } from '../attribution';
import i18n from '../i18n';
import { DeployCityBody } from './DeployCityBody';
import { GitHubIcon } from './GitHubIcon';

describe('DeployCityBody and GitHubIcon', () => {
  it('renders DeployCityBody links and copy in English', async () => {
    await i18n.changeLanguage('en');
    render(
      <I18nextProvider i18n={i18n}>
        <DeployCityBody />
      </I18nextProvider>,
    );

    expect(screen.getByText('Free self-hosting (AGPL-3.0)')).toBeInTheDocument();
    expect(screen.getByText('Custom implementation')).toBeInTheDocument();

    const repoLink = screen.getByRole('link', { name: 'View repository on GitHub' });
    expect(repoLink).toHaveAttribute('href', UPSTREAM_ATTRIBUTION.repoUrl);
    expect(repoLink).toHaveAttribute('rel', 'noopener noreferrer');

    const managedLink = screen.getByRole('link', { name: 'Request implementation' });
    expect(managedLink).toHaveAttribute('href', UPSTREAM_ATTRIBUTION.authorUrl);
    expect(managedLink).toHaveAttribute('rel', 'noopener noreferrer');
  });

  it('renders GitHubIcon with custom size and aria-hidden', () => {
    const { container } = render(<GitHubIcon size={20} className="gh-icon" />);
    const svg = container.querySelector('svg');
    expect(svg).not.toBeNull();
    expect(svg).toHaveAttribute('width', '20');
    expect(svg).toHaveAttribute('height', '20');
    expect(svg).toHaveAttribute('aria-hidden', 'true');
    expect(svg).toHaveClass('gh-icon');
  });
});
