import { useEffect, useMemo, useState, type ReactNode } from 'react';

import { config } from '../config';
import { ThemeContext, type Theme, type ThemePreference } from './theme-context';

const STORAGE_KEY = 'cm-theme';
const media = () => window.matchMedia('(prefers-color-scheme: dark)');

function systemTheme(): Theme {
  return media().matches ? 'dark' : 'light';
}

function initialPreference(): ThemePreference {
  const stored = localStorage.getItem(STORAGE_KEY);
  return stored === 'light' || stored === 'dark' || stored === 'system' ? stored : 'system';
}

export function ThemeProvider({ children }: Readonly<{ children: ReactNode }>) {
  const [preference, setPreference] = useState<ThemePreference>(initialPreference);
  const [system, setSystem] = useState<Theme>(systemTheme);

  const theme = preference === 'system' ? system : preference;

  useEffect(() => {
    const mq = media();
    const onChange = () => setSystem(systemTheme());
    mq.addEventListener('change', onChange);
    return () => mq.removeEventListener('change', onChange);
  }, []);

  useEffect(() => {
    document.documentElement.dataset.theme = theme;
    document.documentElement.style.setProperty('--color-primary', config.theme.primaryColor);
    if (theme === 'dark') {
      document.documentElement.style.removeProperty('--color-secondary');
    } else {
      document.documentElement.style.setProperty('--color-secondary', config.theme.secondaryColor);
    }
    localStorage.setItem(STORAGE_KEY, preference);
  }, [theme, preference]);

  const value = useMemo(() => ({ theme, preference, setPreference }), [theme, preference]);

  return <ThemeContext.Provider value={value}>{children}</ThemeContext.Provider>;
}
