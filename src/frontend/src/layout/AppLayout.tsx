import { useEffect, useRef } from 'react';
import { Link, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { Trans, useTranslation } from 'react-i18next';

import { safeAssetUrl, safeExternalUrl, UPSTREAM_ATTRIBUTION } from '../attribution';
import { useAuth } from '../auth/auth-context';
import { Modal, ModalProvider } from '../components/Modal';
import { useModal } from '../components/modal-context';
import { WelcomeBody } from '../components/Welcome';
import { useAppModals } from '../components/useAppModals';
import { config } from '../config';
import { requestNewReport } from '../map/reportLaunch';
import { getCookie, setCookie } from '../utils/cookies';
import { applyPageSeo } from '../utils/seo';
import { NavbarMenu } from './NavbarMenu';

export function AppLayout() {
  return (
    <ModalProvider>
      <Shell />
    </ModalProvider>
  );
}

const WELCOME_KEY = 'cm-welcomed';
const WELCOME_MAX_AGE = 60 * 60 * 24 * 365;

function Shell() {
  const { t, i18n } = useTranslation();
  const { user, logout } = useAuth();
  const { openLogin, openRegister, openLegal, openDeployCity } = useAppModals();
  const { openModal } = useModal();
  const { pathname } = useLocation();
  const navigate = useNavigate();

  const welcomeHide = useRef(false);
  const welcomeShown = useRef(false);

  useEffect(() => {
    if (pathname !== '/' || welcomeShown.current || getCookie(WELCOME_KEY)) return;
    welcomeShown.current = true;
    welcomeHide.current = false;
    openModal(
      <Modal title={t('welcome.title')}>
        <WelcomeBody onHideForeverChange={(v) => (welcomeHide.current = v)} />
      </Modal>,
      () => {
        if (welcomeHide.current) setCookie(WELCOME_KEY, '1', WELCOME_MAX_AGE);
      },
    );
  }, [pathname, openModal, t]);

  function getPageTitle(
    currentPath: string,
    appName: string,
    translate: (key: string, options?: Record<string, unknown>) => string,
  ): string {
    if (currentPath === '/') {
      return `${appName} - ${translate('app.tagline', { locality: config.localityName })}`;
    }
    if (currentPath === '/my-reports') {
      return `${translate('nav.myReports')} - ${appName}`;
    }
    if (currentPath === '/admin') {
      return `${translate('nav.admin')} - ${appName}`;
    }
    if (currentPath === '/reset-password') {
      return `${translate('auth.forgotTitle')} - ${appName}`;
    }
    return appName;
  }

  useEffect(() => {
    const appName = config.appNameFor(i18n.language);
    const title = getPageTitle(pathname, appName, t);
    applyPageSeo({
      title,
      description:
        pathname === '/' ? t('seo.description', { locality: config.localityName }) : undefined,
      noindex: pathname !== '/',
    });
  }, [pathname, i18n.language, t]);

  const operatorUrl = safeExternalUrl(config.appCompanyUrl);
  const operatorLogoUrl = safeAssetUrl(config.appLogoUrl);

  const renderOperatorBrand = (className: string, logoClassName: string) => {
    const content = operatorLogoUrl ? (
      <img src={operatorLogoUrl} alt={config.appCompany} className={logoClassName} />
    ) : (
      <span className="footer-company-name">{config.appCompany}</span>
    );
    if (operatorUrl) {
      return (
        <a
          className={className}
          href={operatorUrl}
          target="_blank"
          rel="noopener noreferrer"
          aria-label={config.appCompany}
        >
          {content}
        </a>
      );
    }
    return <span className={className}>{content}</span>;
  };

  const renderAttribution = (className: string) => (
    <div className={className}>
      <Trans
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
    </div>
  );

  return (
    <div className="app-shell">
      <header className="app-header">
        <Link to="/" className="brand">
          <h1>{config.appNameFor(i18n.language)}</h1>
        </Link>
        <NavbarMenu
          user={user}
          onLogout={logout}
          onOpenLogin={() => openLogin()}
          onOpenRegister={openRegister}
          onOpenLegal={openLegal}
          onOpenDeployCity={openDeployCity}
          onNewReport={() => {
            requestNewReport();
            navigate('/');
          }}
          operatorBrand={renderOperatorBrand('navbar-mobile-brand', 'navbar-mobile-logo')}
          attribution={renderAttribution('navbar-mobile-attribution')}
        />
      </header>
      <main>
        <Outlet />
      </main>
      <footer className="app-footer">
        <div className="footer-info">
          <span className="footer-app">{config.appNameFor(i18n.language)}</span>
          <span className="footer-tagline">
            {t('app.tagline', { locality: config.localityName })}
          </span>
        </div>
        <nav className="footer-links" aria-label={t('legal.nav')}>
          <button type="button" className="linklike" onClick={() => openLegal('privacy')}>
            {t('legal.privacy')}
          </button>
          <button type="button" className="linklike" onClick={() => openLegal('terms')}>
            {t('legal.terms')}
          </button>
          <button type="button" className="linklike" onClick={() => openLegal('cookies')}>
            {t('legal.cookies')}
          </button>
        </nav>
        <div className="footer-meta">
          {renderOperatorBrand('footer-brand', 'footer-logo')}
          {renderAttribution('footer-attribution')}
        </div>
      </footer>
    </div>
  );
}
