import { describe, expect, it, vi, beforeEach } from 'vitest';
import { render, screen, fireEvent, act, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { I18nextProvider } from 'react-i18next';

import { UPSTREAM_ATTRIBUTION } from '../attribution';
import { AuthContext, type SessionUser } from '../auth/auth-context';
import { ModalProvider } from '../components/Modal';
import { useAppModals } from '../components/useAppModals';
import i18n from '../i18n';
import { ThemeContext, type ThemePreference } from '../theme/theme-context';
import { NavbarMenu } from './NavbarMenu';

const citizenUser: SessionUser = {
  alias: 'Ana',
  email: 'ana@example.com',
  phone: null,
  level: 2,
  role: 'User',
};

const adminUser: SessionUser = {
  alias: 'Luis',
  email: 'luis@example.com',
  phone: null,
  level: 3,
  role: 'Admin',
};

interface RenderOptions {
  user?: SessionUser | null;
  onLogout?: () => void;
  onNewReport?: () => void;
}

function Harness({ user = null, onLogout = vi.fn(), onNewReport = vi.fn() }: RenderOptions) {
  const { openLogin, openRegister, openLegal, openDeployCity } = useAppModals();

  return (
    <header className="app-header">
      <a href="/" className="brand">
        <h1>Monitor Ciudadano</h1>
      </a>
      <NavbarMenu
        user={user}
        onLogout={onLogout}
        onOpenLogin={() => openLogin()}
        onOpenRegister={openRegister}
        onOpenLegal={openLegal}
        onOpenDeployCity={openDeployCity}
        onNewReport={onNewReport}
        operatorBrand={<span>Operator</span>}
        attribution={<span>Attribution</span>}
      />
    </header>
  );
}

function renderMenu(options: RenderOptions = {}) {
  const setPreference = vi.fn<(pref: ThemePreference) => void>();
  const authValue = {
    user: options.user ?? null,
    loading: false,
    login: vi.fn(),
    register: vi.fn(),
    loginWithToken: vi.fn(),
    logout: options.onLogout ?? vi.fn(),
  };

  return render(
    <MemoryRouter>
      <I18nextProvider i18n={i18n}>
        <ThemeContext.Provider value={{ theme: 'light', preference: 'light', setPreference }}>
          <AuthContext.Provider value={authValue}>
            <ModalProvider>
              <button type="button">Outside target</button>
              <Harness {...options} />
            </ModalProvider>
          </AuthContext.Provider>
        </ThemeContext.Provider>
      </I18nextProvider>
    </MemoryRouter>,
  );
}

describe('NavbarMenu', () => {
  beforeEach(async () => {
    vi.clearAllMocks();
    Object.defineProperty(window, 'matchMedia', {
      writable: true,
      configurable: true,
      value: vi.fn().mockImplementation((query: string) => ({
        matches: false,
        media: query,
        onchange: null,
        addListener: vi.fn(),
        removeListener: vi.fn(),
        addEventListener: vi.fn(),
        removeEventListener: vi.fn(),
        dispatchEvent: vi.fn(),
      })),
    });
    if (i18n.resolvedLanguage !== 'es') {
      await act(async () => {
        await i18n.changeLanguage('es');
      });
    }
  });

  it('keeps all navbar buttons hidden inside the dropdown until opened', () => {
    renderMenu();

    const trigger = screen.getByRole('button', { name: 'Menú' });
    expect(trigger).toHaveAttribute('aria-expanded', 'false');
    expect(trigger).not.toHaveAttribute('aria-haspopup');
    expect(screen.queryByRole('link', { name: 'Mapa' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Iniciar sesión' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Registrarse' })).not.toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Ver repositorio' })).not.toBeInTheDocument();
  });

  it('shows guest navigation, preferences, repository link, slots, and city CTA when opened', async () => {
    const user = userEvent.setup();
    renderMenu();

    await user.click(screen.getByRole('button', { name: 'Menú' }));

    expect(screen.getByRole('region', { name: 'Menú' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Iniciar sesión' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Registrarse' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Mapa' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Nuevo reporte' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Idioma' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Tema' })).toBeInTheDocument();
    expect(screen.getByText('Operator')).toBeInTheDocument();
    expect(screen.getByText('Attribution')).toBeInTheDocument();

    const repoLink = screen.getByRole('link', { name: 'Ver repositorio' });
    expect(repoLink).toHaveAttribute('href', UPSTREAM_ATTRIBUTION.repoUrl);
    expect(repoLink).toHaveAttribute('target', '_blank');
    expect(repoLink).toHaveAttribute('rel', 'noopener noreferrer');

    expect(screen.getByRole('button', { name: /Implementa en tu ciudad/i })).toBeInTheDocument();
  });

  it('renders user card and protected nav items for authenticated citizens', async () => {
    const user = userEvent.setup();
    const onLogout = vi.fn();
    renderMenu({ user: citizenUser, onLogout });

    await user.click(screen.getByRole('button', { name: 'Ana - Menú' }));
    const region = screen.getByRole('region', { name: 'Menú' });
    expect(within(region).getByText('Ana')).toBeInTheDocument();
    expect(within(region).getByText('Ciudadano activo')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Iniciar sesión' })).not.toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Mis reportes' })).toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Administración' })).not.toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Cerrar sesión' }));
    expect(onLogout).toHaveBeenCalledTimes(1);
    expect(screen.queryByRole('region', { name: 'Menú' })).not.toBeInTheDocument();
  });

  it('renders user card and admin navigation for admin users', async () => {
    const user = userEvent.setup();
    renderMenu({ user: adminUser });

    await user.click(screen.getByRole('button', { name: 'Luis - Menú' }));
    const region = screen.getByRole('region', { name: 'Menú' });
    expect(within(region).getByText('Luis')).toBeInTheDocument();
    expect(within(region).getByText('Monitor comunitario')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Cerrar sesión' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Mis reportes' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Administración' })).toBeInTheDocument();
  });

  it('toggles closed on trigger click, backdrop click, and invokes new report callback', async () => {
    const user = userEvent.setup();
    const onNewReport = vi.fn();
    renderMenu({ onNewReport });

    const trigger = screen.getByRole('button', { name: 'Menú' });
    await user.click(trigger);
    expect(screen.getByRole('region', { name: 'Menú' })).toBeInTheDocument();

    await user.click(trigger);
    expect(screen.queryByRole('region', { name: 'Menú' })).not.toBeInTheDocument();

    await user.click(trigger);
    const backdrop = document.querySelector('.navbar-menu-backdrop');
    expect(backdrop).not.toBeNull();
    fireEvent.click(backdrop!);
    expect(screen.queryByRole('region', { name: 'Menú' })).not.toBeInTheDocument();

    await user.click(trigger);
    await user.click(screen.getByRole('button', { name: 'Nuevo reporte' }));
    expect(onNewReport).toHaveBeenCalledTimes(1);
    expect(screen.queryByRole('region', { name: 'Menú' })).not.toBeInTheDocument();
  });

  it('closes on outside click and Escape even when a non-portal .select-list exists', async () => {
    const user = userEvent.setup();
    render(
      <div>
        <ul className="select-list" role="listbox">
          <li role="option" aria-selected="false">
            Map result
          </li>
        </ul>
      </div>,
    );
    renderMenu();

    const trigger = screen.getByRole('button', { name: 'Menú' });
    await user.click(trigger);
    fireEvent.keyDown(document, { key: 'Escape' });
    expect(screen.queryByRole('region', { name: 'Menú' })).not.toBeInTheDocument();

    await user.click(trigger);
    fireEvent.mouseDown(screen.getByRole('option', { name: 'Map result' }));
    expect(screen.queryByRole('region', { name: 'Menú' })).not.toBeInTheDocument();
  });

  it('closes on outside click without closing when selecting inside a portaled Select listbox', async () => {
    const user = userEvent.setup();
    renderMenu();

    await user.click(screen.getByRole('button', { name: 'Menú' }));
    await user.click(screen.getByRole('button', { name: 'Idioma' }));

    const englishOption = screen.getByRole('option', { name: 'English' });
    fireEvent.mouseDown(englishOption);

    expect(i18n.resolvedLanguage).toBe('en');
    expect(screen.getByRole('region', { name: 'Menu' })).toBeInTheDocument();

    fireEvent.mouseDown(screen.getByRole('button', { name: 'Outside target' }));
    expect(screen.queryByRole('region', { name: 'Menu' })).not.toBeInTheDocument();
  });

  it('closes on Escape and restores focus, but defers while an inner Select listbox is open', async () => {
    const user = userEvent.setup();
    renderMenu();

    const trigger = screen.getByRole('button', { name: 'Menú' });
    await user.click(trigger);

    const langTrigger = screen.getByRole('button', { name: 'Idioma' });
    await user.click(langTrigger);
    expect(screen.getByRole('listbox', { name: 'Idioma' })).toBeInTheDocument();

    fireEvent.keyDown(langTrigger, { key: 'Escape' });
    expect(screen.queryByRole('listbox', { name: 'Idioma' })).not.toBeInTheDocument();
    expect(screen.getByRole('region', { name: 'Menú' })).toBeInTheDocument();

    fireEvent.keyDown(document, { key: 'Escape' });
    expect(screen.queryByRole('region', { name: 'Menú' })).not.toBeInTheDocument();
    expect(trigger).toHaveFocus();
  });

  it('opens the deploy-for-your-city modal with repository and custom implementation links', async () => {
    const user = userEvent.setup();
    renderMenu();

    await user.click(screen.getByRole('button', { name: 'Menú' }));
    await user.click(screen.getByRole('button', { name: /Implementa en tu ciudad/i }));

    expect(screen.queryByRole('region', { name: 'Menú' })).not.toBeInTheDocument();
    expect(
      screen.getByRole('heading', { name: 'Implementa en tu ciudad o zona personalizada' }),
    ).toBeInTheDocument();

    const repoAction = screen.getByRole('link', { name: 'Ver repositorio en GitHub' });
    expect(repoAction).toHaveAttribute('href', UPSTREAM_ATTRIBUTION.repoUrl);
    expect(repoAction).toHaveAttribute('target', '_blank');
    expect(repoAction).toHaveAttribute('rel', 'noopener noreferrer');

    const managedAction = screen.getByRole('link', { name: 'Solicitar implementación' });
    expect(managedAction).toHaveAttribute('href', UPSTREAM_ATTRIBUTION.authorUrl);
    expect(managedAction).toHaveAttribute('target', '_blank');
    expect(managedAction).toHaveAttribute('rel', 'noopener noreferrer');
  });
});
