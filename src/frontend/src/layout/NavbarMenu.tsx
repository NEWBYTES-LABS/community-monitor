import { useCallback, useEffect, useId, useRef, useState, type ReactNode } from 'react';
import { NavLink } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import {
  ArrowRight,
  ChevronDown,
  ExternalLink,
  FileText,
  LogIn,
  LogOut,
  Map as MapIcon,
  Menu,
  Plus,
  Rocket,
  Shield,
  UserPlus,
  X,
} from 'lucide-react';

import { UPSTREAM_ATTRIBUTION } from '../attribution';
import type { SessionUser } from '../auth/auth-context';
import { GitHubIcon } from '../components/GitHubIcon';
import { InstallButton } from '../components/InstallButton';
import { LanguageSwitcher } from '../components/LanguageSwitcher';
import { ThemeToggle } from '../components/ThemeToggle';
import type { LegalDocKey } from '../components/useAppModals';

interface NavbarMenuProps {
  user: SessionUser | null;
  onLogout: () => void;
  onOpenLogin: () => void;
  onOpenRegister: () => void;
  onOpenLegal: (docKey: LegalDocKey) => void;
  onOpenDeployCity: () => void;
  onNewReport: () => void;
  operatorBrand: ReactNode;
  attribution: ReactNode;
}

interface NavbarMenuTriggerProps {
  open: boolean;
  menuId: string;
  user: SessionUser | null;
  onToggle: () => void;
  triggerRef: React.RefObject<HTMLButtonElement | null>;
}

function NavbarMenuTrigger({
  open,
  menuId,
  user,
  onToggle,
  triggerRef,
}: Readonly<NavbarMenuTriggerProps>) {
  const { t } = useTranslation();
  const chevronClass = open ? 'navbar-menu-chevron up' : 'navbar-menu-chevron';
  const ariaLabel = user ? `${user.alias} - ${t('nav.menu')}` : t('nav.menu');

  return (
    <button
      ref={triggerRef}
      type="button"
      className="navbar-menu-trigger"
      aria-expanded={open}
      aria-controls={menuId}
      aria-label={ariaLabel}
      onClick={onToggle}
    >
      {user ? (
        <>
          <span className="navbar-user-avatar" aria-hidden="true">
            {user.alias.charAt(0).toUpperCase()}
          </span>
          <span className="navbar-user-alias">{user.alias}</span>
        </>
      ) : (
        <>
          {open ? <X size={18} aria-hidden="true" /> : <Menu size={18} aria-hidden="true" />}
          <span className="navbar-menu-trigger-label">{t('nav.menu')}</span>
        </>
      )}
      <ChevronDown size={15} className={chevronClass} aria-hidden="true" />
    </button>
  );
}

interface NavbarUserCardProps {
  user: SessionUser;
  onLogout: () => void;
}

function NavbarUserCard({ user, onLogout }: Readonly<NavbarUserCardProps>) {
  const { t } = useTranslation();

  return (
    <div className="navbar-user-card">
      <span className="navbar-user-avatar navbar-user-avatar-lg" aria-hidden="true">
        {user.alias.charAt(0).toUpperCase()}
      </span>
      <div className="navbar-user-info">
        <span className="navbar-user-name">{user.alias}</span>
        <span className="navbar-user-level">{t(`level.${user.level}`)}</span>
      </div>
      <button
        type="button"
        className="icon-btn navbar-user-logout"
        aria-label={t('nav.logout')}
        title={t('nav.logout')}
        onClick={onLogout}
      >
        <LogOut size={17} aria-hidden="true" />
      </button>
    </div>
  );
}

export function NavbarMenu({
  user,
  onLogout,
  onOpenLogin,
  onOpenRegister,
  onOpenLegal,
  onOpenDeployCity,
  onNewReport,
  operatorBrand,
  attribution,
}: Readonly<NavbarMenuProps>) {
  const { t } = useTranslation();
  const [open, setOpen] = useState(false);
  const menuRef = useRef<HTMLDivElement>(null);
  const triggerRef = useRef<HTMLButtonElement>(null);
  const menuId = useId();

  const closeMenu = useCallback(() => setOpen(false), []);

  useEffect(() => {
    if (!open) return undefined;

    const onDown = (e: MouseEvent) => {
      if (e.target instanceof Element && e.target.closest('[data-select-portal="true"]')) {
        return;
      }
      if (menuRef.current && e.target instanceof Node && !menuRef.current.contains(e.target)) {
        setOpen(false);
      }
    };

    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key !== 'Escape') return;
      if (document.querySelector('[data-select-portal="true"]')) return;
      setOpen(false);
      triggerRef.current?.focus();
    };

    document.addEventListener('mousedown', onDown);
    document.addEventListener('keydown', onKeyDown);
    return () => {
      document.removeEventListener('mousedown', onDown);
      document.removeEventListener('keydown', onKeyDown);
    };
  }, [open]);

  const handleLegal = (docKey: LegalDocKey) => {
    closeMenu();
    onOpenLegal(docKey);
  };

  return (
    <div ref={menuRef} className="navbar-menu">
      <NavbarMenuTrigger
        open={open}
        menuId={menuId}
        user={user}
        triggerRef={triggerRef}
        onToggle={() => setOpen((o) => !o)}
      />
      {open && (
        <>
          <div className="navbar-menu-backdrop" aria-hidden="true" onClick={closeMenu} />
          <section id={menuId} className="navbar-menu-dropdown" aria-label={t('nav.menu')}>
            <div className="navbar-menu-section">
              {user ? (
                <NavbarUserCard
                  user={user}
                  onLogout={() => {
                    closeMenu();
                    onLogout();
                  }}
                />
              ) : (
                <div className="navbar-menu-auth">
                  <button
                    type="button"
                    className="btn"
                    onClick={() => {
                      closeMenu();
                      onOpenLogin();
                    }}
                  >
                    <LogIn size={15} aria-hidden="true" />
                    {t('nav.login')}
                  </button>
                  <button
                    type="button"
                    className="btn btn-primary"
                    onClick={() => {
                      closeMenu();
                      onOpenRegister();
                    }}
                  >
                    <UserPlus size={15} aria-hidden="true" />
                    {t('nav.register')}
                  </button>
                </div>
              )}
            </div>

            <div className="navbar-menu-section navbar-menu-nav-section">
              <nav className="navbar-menu-nav" aria-label={t('nav.navigation')}>
                <NavLink to="/" end className="navbar-menu-item" onClick={closeMenu}>
                  <MapIcon size={16} aria-hidden="true" />
                  <span>{t('nav.map')}</span>
                </NavLink>
                {user && (
                  <NavLink to="/my-reports" className="navbar-menu-item" onClick={closeMenu}>
                    <FileText size={16} aria-hidden="true" />
                    <span>{t('nav.myReports')}</span>
                  </NavLink>
                )}
                {user?.role === 'Admin' && (
                  <NavLink to="/admin" className="navbar-menu-item" onClick={closeMenu}>
                    <Shield size={16} aria-hidden="true" />
                    <span>{t('nav.admin')}</span>
                  </NavLink>
                )}
              </nav>
              <button
                type="button"
                className="btn btn-primary btn-block navbar-menu-newreport"
                onClick={() => {
                  closeMenu();
                  onNewReport();
                }}
              >
                <Plus size={15} aria-hidden="true" />
                {t('report.new')}
              </button>
              <InstallButton className="btn btn-block" withIcon onClick={closeMenu} />
            </div>

            <div className="navbar-menu-section">
              <div className="navbar-menu-prefs">
                <LanguageSwitcher />
                <ThemeToggle />
              </div>
            </div>

            <div className="navbar-menu-section navbar-menu-project">
              <a
                href={UPSTREAM_ATTRIBUTION.repoUrl}
                target="_blank"
                rel="noopener noreferrer"
                className="navbar-menu-item navbar-menu-repo"
                onClick={closeMenu}
              >
                <GitHubIcon size={16} />
                <span>{t('nav.viewRepository')}</span>
                <ExternalLink size={14} className="navbar-menu-external" aria-hidden="true" />
              </a>
              <button
                type="button"
                className="navbar-menu-cta"
                onClick={() => {
                  closeMenu();
                  onOpenDeployCity();
                }}
              >
                <span className="navbar-menu-cta-icon" aria-hidden="true">
                  <Rocket size={16} />
                </span>
                <span className="navbar-menu-cta-copy">
                  <span className="navbar-menu-cta-title">{t('deployCta.menuTitle')}</span>
                  <span className="navbar-menu-cta-subtitle">{t('deployCta.menuSubtitle')}</span>
                </span>
                <ArrowRight size={15} className="navbar-menu-cta-arrow" aria-hidden="true" />
              </button>
            </div>

            <div className="navbar-menu-section navbar-menu-mobile-footer">
              <div className="navbar-mobile-brand-wrap">{operatorBrand}</div>
              <div className="navbar-mobile-legal">
                <button type="button" className="linklike" onClick={() => handleLegal('privacy')}>
                  {t('legal.privacy')}
                </button>
                <button type="button" className="linklike" onClick={() => handleLegal('terms')}>
                  {t('legal.terms')}
                </button>
                <button type="button" className="linklike" onClick={() => handleLegal('cookies')}>
                  {t('legal.cookies')}
                </button>
              </div>
              {attribution}
            </div>
          </section>
        </>
      )}
    </div>
  );
}
