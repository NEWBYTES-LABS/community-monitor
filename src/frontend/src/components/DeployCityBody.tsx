import { useTranslation } from 'react-i18next';
import { ExternalLink, Rocket } from 'lucide-react';

import { UPSTREAM_ATTRIBUTION } from '../attribution';
import { GitHubIcon } from './GitHubIcon';

export function DeployCityBody() {
  const { t } = useTranslation();

  return (
    <div className="deploy-cta form-stack">
      <p className="deploy-cta-intro">{t('deployCta.body')}</p>
      <section className="deploy-cta-card">
        <h3>
          <GitHubIcon size={16} />
          {t('deployCta.selfHostTitle')}
        </h3>
        <p>{t('deployCta.selfHostBody')}</p>
        <a
          href={UPSTREAM_ATTRIBUTION.repoUrl}
          target="_blank"
          rel="noopener noreferrer"
          className="btn btn-primary btn-block"
        >
          <GitHubIcon size={16} />
          {t('deployCta.selfHostAction')}
          <ExternalLink size={14} aria-hidden="true" />
        </a>
      </section>
      <section className="deploy-cta-card">
        <h3>
          <Rocket size={16} aria-hidden="true" />
          {t('deployCta.managedTitle')}
        </h3>
        <p>{t('deployCta.managedBody')}</p>
        <a
          href={UPSTREAM_ATTRIBUTION.authorUrl}
          target="_blank"
          rel="noopener noreferrer"
          className="btn btn-block"
        >
          {t('deployCta.managedAction')}
          <ExternalLink size={14} aria-hidden="true" />
        </a>
      </section>
    </div>
  );
}
