import { Fragment, type ReactNode } from 'react';
import { Trans, useTranslation } from 'react-i18next';

import { safeExternalUrl, UPSTREAM_ATTRIBUTION } from '../attribution';
import { config } from '../config';
import { legalVars, substituteVars } from './substituteVars';

type LegalBlock = { p?: string; h3?: string; ul?: string[] };
type LegalSection = { h: string; blocks?: LegalBlock[] };

function getPartKey(part: string, index: number): string {
  return `part-${index}-${part}`;
}

function getSegmentKey(raw: string, index: number): string {
  return `seg-${index}-${raw}`;
}

function renderCompanySegments(
  raw: string,
  company: string,
  companyUrl: string | undefined,
  linkifyCompany: boolean,
): ReactNode {
  const parts = raw.split(/(\{\{APP_COMPANY\}\})/g);
  if (parts.length === 1) {
    return substituteVars(raw);
  }
  return parts.map((part, j) => {
    const key = getPartKey(part, j);
    if (part === '{{APP_COMPANY}}') {
      const label = company || substituteVars(part);
      if (linkifyCompany && company && companyUrl) {
        return (
          <a key={key} href={companyUrl} target="_blank" rel="noopener noreferrer">
            {label}
          </a>
        );
      }
      return <Fragment key={key}>{label}</Fragment>;
    }
    return <Fragment key={key}>{substituteVars(part)}</Fragment>;
  });
}

function renderBody(text: string, linkifyCompany = true): ReactNode {
  const company = config.appCompany.trim();
  const companyUrl = safeExternalUrl(config.appCompanyUrl);
  const segments = text.split(/(\*\*[^*]+\*\*)/g);
  return segments.map((seg, i) => {
    const bold = seg.startsWith('**');
    const raw = bold ? seg.slice(2, -2) : seg;
    const inner = renderCompanySegments(raw, company, companyUrl, linkifyCompany);
    const key = getSegmentKey(raw, i);
    return bold ? <strong key={key}>{inner}</strong> : <Fragment key={key}>{inner}</Fragment>;
  });
}

function filterContactListItems(items: string[]): string[] {
  const filtered = items.filter((item) => {
    const hidesEmail = item.includes('{{CONTACT_EMAIL}}') && !config.contactEmail.trim();
    const hidesPhone = item.includes('{{CONTACT_PHONE}}') && !config.contactPhone.trim();
    return !(hidesEmail || hidesPhone);
  });
  return filtered.length > 0 ? filtered : items;
}

function renderBlock(block: LegalBlock, key: string): ReactNode {
  if (block.p) return <p key={key}>{renderBody(block.p)}</p>;
  if (block.h3) return <h3 key={key}>{renderBody(block.h3)}</h3>;
  if (block.ul) {
    const items = filterContactListItems(block.ul);
    return (
      <ul key={key}>
        {items.map((item) => (
          <li key={item}>{renderBody(item)}</li>
        ))}
      </ul>
    );
  }
  return null;
}

export function LegalDoc({ docKey }: Readonly<{ docKey: 'privacy' | 'terms' | 'cookies' }>) {
  const { t } = useTranslation('legal');
  const sections = t(`${docKey}.sections`, { returnObjects: true }) as LegalSection[];
  const list = Array.isArray(sections) ? sections : [];

  return (
    <article className="legal-doc">
      <h1>{t(`${docKey}.title`, { ...legalVars() })}</h1>
      <p className="legal-updated">{t(`${docKey}.updated`)}</p>
      {list.length > 1 && (
        <nav className="legal-toc">
          <p>{t(`${docKey}.toc`)}</p>
          <ul>
            {list.map((s) => (
              <li key={`toc-${docKey}-${s.h}`}>
                <a href={`#legal-${docKey}-${s.h}`}>{renderBody(s.h, false)}</a>
              </li>
            ))}
          </ul>
        </nav>
      )}
      {list.map((s) => (
        <section key={`sec-${docKey}-${s.h}`}>
          <h2 id={`legal-${docKey}-${s.h}`}>{renderBody(s.h)}</h2>
          {(s.blocks ?? []).map((b, j) => renderBlock(b, `blk-${s.h}-${j}-${b.p ?? b.h3 ?? ''}`))}
        </section>
      ))}
      <footer className="legal-attribution">
        <Trans
          ns="common"
          i18nKey="attribution.poweredBy"
          components={{
            project: (
              <a href={UPSTREAM_ATTRIBUTION.repoUrl} target="_blank" rel="noopener noreferrer">
                {UPSTREAM_ATTRIBUTION.projectName}
              </a>
            ),
            author: (
              <a href={UPSTREAM_ATTRIBUTION.authorUrl} target="_blank" rel="noopener noreferrer">
                {UPSTREAM_ATTRIBUTION.authorName}
              </a>
            ),
            license: (
              <a href={UPSTREAM_ATTRIBUTION.licenseUrl} target="_blank" rel="noopener noreferrer">
                {UPSTREAM_ATTRIBUTION.licenseName}
              </a>
            ),
          }}
        />
      </footer>
    </article>
  );
}
