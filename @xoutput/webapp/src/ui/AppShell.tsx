import React, { ReactNode, useEffect, useRef, useState } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { useNotificationsQuery } from '../queries/useNotificationsQuery';
import { useEmulatorsQuery, useInfoQuery } from '../queries/useSystemQueries';
import { useThemeScheme } from './theme/useThemeScheme';

type NavItem = {
  index: string;
  label: string;
  to: string;
  matchPrefix?: string;
  badge?: number;
};

const ROUTE_TITLES: Array<{ prefix: string; title: string }> = [
  { prefix: '/mapped/controllers/', title: 'Controller Mapping | XOutput' },
  { prefix: '/mapped/controllers', title: 'Mapped Controllers | XOutput' },
  { prefix: '/emulated/controllers', title: 'Active Virtual Controllers | XOutput' },
  { prefix: '/inputs/', title: 'Input Hardware Inspector | XOutput' },
  { prefix: '/inputs', title: 'Input Hardware | XOutput' },
  { prefix: '/web-controller', title: 'Web Gamepad | XOutput' },
  { prefix: '/inputreader', title: 'Browser Gamepad Reader | XOutput' },
  { prefix: '/notifications', title: 'Notifications | XOutput' },
  { prefix: '/', title: 'Mapped Controllers | XOutput' },
];

export const AppShell = ({ children }: { children: ReactNode }) => {
  const location = useLocation();
  const { theme, toggleTheme } = useThemeScheme();
  const drawerRef = useRef<HTMLDialogElement>(null);
  const [drawerOpen, setDrawerOpen] = useState(false);

  const { data: notifications } = useNotificationsQuery();
  const { data: emulators } = useEmulatorsQuery();
  const { data: info } = useInfoQuery();

  const unreadCount = (notifications ?? []).filter((n) => !n.acknowledged).length;
  const vigemInstalled = Boolean(emulators?.ViGEm?.installed);
  const scpInstalled = Boolean(emulators?.SCPToolkit?.installed);

  useEffect(() => {
    const match = ROUTE_TITLES.find((r) =>
      r.prefix === '/' ? location.pathname === '/' : location.pathname.startsWith(r.prefix)
    );
    document.title = match ? match.title : 'XOutput Controller Utility';
  }, [location.pathname]);

  const openDrawer = () => {
    const dialog = drawerRef.current;
    if (dialog && !dialog.open) {
      dialog.showModal();
      setDrawerOpen(true);
    }
  };

  const closeDrawer = () => {
    const dialog = drawerRef.current;
    if (dialog && dialog.open) {
      dialog.close();
    }
    setDrawerOpen(false);
  };

  useEffect(() => {
    const dialog = drawerRef.current;
    if (!dialog) return;
    const onClose = () => setDrawerOpen(false);
    dialog.addEventListener('close', onClose);
    return () => dialog.removeEventListener('close', onClose);
  }, []);

  const navItems: NavItem[] = [
    { index: '01', label: 'Mapped Controllers', to: '/', matchPrefix: '/mapped/controllers' },
    { index: '02', label: 'Active Virtual', to: '/emulated/controllers', matchPrefix: '/emulated/controllers' },
    { index: '03', label: 'Input Hardware', to: '/inputs', matchPrefix: '/inputs' },
    { index: '04', label: 'Web Gamepad', to: '/web-controller', matchPrefix: '/web-controller' },
    { index: '05', label: 'Browser Gamepad', to: '/inputreader', matchPrefix: '/inputreader' },
    { index: '06', label: 'Notifications', to: '/notifications', matchPrefix: '/notifications', badge: unreadCount },
  ];

  const isCurrent = (item: NavItem) => {
    if (item.to === '/') {
      return location.pathname === '/' || location.pathname.startsWith('/mapped/controllers');
    }
    return location.pathname.startsWith(item.matchPrefix ?? item.to);
  };

  const renderNavLinks = (onNavigate?: () => void) => (
    <ul className="nav-list">
      {navItems.map((item) => {
        const current = isCurrent(item);
        return (
          <li key={item.to}>
            <Link
              to={item.to}
              className="nav-link"
              aria-current={current ? 'page' : undefined}
              onClick={onNavigate}
            >
              <span>
                <span className="nav-index tabular">{item.index}</span>
                {item.label}
              </span>
              {item.badge && item.badge > 0 ? (
                <span className="nav-badge tabular" aria-label={`${item.badge} unread`}>
                  {item.badge}
                </span>
              ) : null}
            </Link>
          </li>
        );
      })}
    </ul>
  );

  return (
    <div className="app-shell">
      <a href="#main-content" className="skip-link visually-hidden">
        Skip to main content
      </a>

      <aside className="rail" aria-label="Workspace sidebar">
        <div>
          <div className="brand">
            <Link to="/" className="brand-mark">
              XOUTPUT
            </Link>
            <span className="brand-sub">DirectInput to XInput Telemetry</span>
          </div>

          <nav aria-label="Primary" style={{ marginTop: '16px' }}>
            <p className="nav-group-label">Console Sections</p>
            {renderNavLinks()}
          </nav>
        </div>

        <div className="rail-footer">
          <div className="driver-box">
            <span style={{ color: 'var(--muted)', fontWeight: 600 }}>Emulation Drivers</span>
            <span className="status-chip" style={{ justifyContent: 'flex-start' }}>
              <span className={`status-dot ${vigemInstalled ? 'active' : 'error'}`} aria-hidden="true" />
              ViGEmBus: {vigemInstalled ? 'Ready' : 'Missing'}
            </span>
            {scpInstalled ? (
              <span className="status-chip" style={{ justifyContent: 'flex-start' }}>
                <span className="status-dot warn" aria-hidden="true" />
                SCPToolkit: Legacy Ready
              </span>
            ) : null}
          </div>

          <button type="button" className="btn btn-sm" onClick={toggleTheme} style={{ width: '100%' }}>
            Theme: {theme === 'dark' ? 'Dark (Carbon)' : 'Light (Manual)'}
          </button>
        </div>
      </aside>

      <div className="main-column">
        <header className="mobile-bar">
          <button
            type="button"
            className="btn btn-sm"
            aria-expanded={drawerOpen}
            aria-controls="mobile-nav-drawer"
            onClick={openDrawer}
          >
            Menu
          </button>
          <Link to="/" className="brand-mark" style={{ fontSize: '1.2rem' }}>
            XOUTPUT
          </Link>
          <button type="button" className="btn btn-sm" onClick={toggleTheme}>
            {theme === 'dark' ? 'Dark' : 'Light'}
          </button>
        </header>

        <dialog
          id="mobile-nav-drawer"
          ref={drawerRef}
          className="mobile-drawer"
          aria-label="Mobile navigation"
          onClick={(e) => {
            if (e.target === drawerRef.current) {
              closeDrawer();
            }
          }}
        >
          <div style={{ padding: '16px', display: 'flex', flexDirection: 'column', gap: '16px', height: '100%' }}>
            <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', paddingBottom: '12px', borderBottom: '1px solid var(--border-subtle)' }}>
              <span className="brand-mark" style={{ fontSize: '1.25rem' }}>
                XOUTPUT
              </span>
              <button type="button" className="btn btn-sm" onClick={closeDrawer} autoFocus>
                Close
              </button>
            </div>
            <nav aria-label="Mobile Primary">{renderNavLinks(closeDrawer)}</nav>
            <div className="rail-footer" style={{ marginTop: 'auto' }}>
              <div className="driver-box">
                <span style={{ color: 'var(--muted)', fontWeight: 600 }}>ViGEmBus</span>
                <span>{vigemInstalled ? 'Installed & Ready' : 'Not installed'}</span>
              </div>
              <button type="button" className="btn btn-sm" onClick={toggleTheme} style={{ width: '100%' }}>
                Theme: {theme === 'dark' ? 'Dark (Carbon)' : 'Light (Manual)'}
              </button>
            </div>
          </div>
        </dialog>

        <main className="main-content">{children}</main>

        <footer className="app-footer">
          <span>XOutput Controller Utility {info?.version ? `v${info.version}` : ''}</span>
          <span>MIT License</span>
        </footer>
      </div>
    </div>
  );
};
