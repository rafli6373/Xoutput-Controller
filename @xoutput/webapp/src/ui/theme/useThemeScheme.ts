import { useCallback, useEffect, useState } from 'react';

export type ResolvedTheme = 'dark' | 'light';

function getSystemTheme(): ResolvedTheme {
  if (typeof window !== 'undefined' && window.matchMedia) {
    return window.matchMedia('(prefers-color-scheme: light)').matches ? 'light' : 'dark';
  }
  return 'dark';
}

function getStoredOverride(): ResolvedTheme | null {
  try {
    const val = localStorage.getItem('color-scheme');
    return val === 'light' || val === 'dark' ? val : null;
  } catch {
    return null;
  }
}

function applyScheme(override: ResolvedTheme | null): ResolvedTheme {
  const resolved = override ?? getSystemTheme();
  const meta = document.querySelector('meta[name="color-scheme"]');
  if (meta) {
    meta.setAttribute('content', override ?? 'light dark');
  }
  document.documentElement.dataset.theme = resolved;
  return resolved;
}

export function useThemeScheme() {
  const [theme, setTheme] = useState<ResolvedTheme>(() => applyScheme(getStoredOverride()));

  useEffect(() => {
    const media = window.matchMedia('(prefers-color-scheme: light)');
    const onMediaChange = () => {
      if (!getStoredOverride()) {
        setTheme(applyScheme(null));
      }
    };
    const onStorage = (e: StorageEvent) => {
      if (e.key === 'color-scheme') {
        setTheme(applyScheme(getStoredOverride()));
      }
    };
    media.addEventListener('change', onMediaChange);
    window.addEventListener('storage', onStorage);
    return () => {
      media.removeEventListener('change', onMediaChange);
      window.removeEventListener('storage', onStorage);
    };
  }, []);

  const toggleTheme = useCallback(() => {
    const current = theme;
    const target: ResolvedTheme = current === 'dark' ? 'light' : 'dark';
    const system = getSystemTheme();
    try {
      if (target === system) {
        localStorage.removeItem('color-scheme');
        setTheme(applyScheme(null));
      } else {
        localStorage.setItem('color-scheme', target);
        setTheme(applyScheme(target));
      }
    } catch {
      setTheme(applyScheme(target));
    }
  }, [theme]);

  return { theme, toggleTheme };
}
