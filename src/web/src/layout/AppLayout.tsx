import type { CSSProperties } from 'react';
import { NavLink, Outlet } from 'react-router-dom';

const navLinkStyle = ({ isActive }: { isActive: boolean }): CSSProperties => ({
  fontWeight: isActive ? 600 : 400,
  textDecoration: 'none',
  color: 'inherit',
  padding: '0.35rem 0.65rem',
  borderRadius: 6,
  backgroundColor: isActive ? 'var(--nav-active-bg)' : 'transparent',
});

export function AppLayout() {
  return (
    <div className="app-shell">
      <header className="app-header">
        <NavLink to="/" className="app-brand">
          Volunteer Broker
        </NavLink>
        <nav className="app-nav" aria-label="Primary">
          <NavLink to="/" end style={navLinkStyle}>
            Home
          </NavLink>
          <NavLink to="/volunteer" style={navLinkStyle}>
            Volunteer
          </NavLink>
          <NavLink to="/organisation" style={navLinkStyle}>
            Organisation
          </NavLink>
          <NavLink to="/requests/on-behalf" style={navLinkStyle}>
            On behalf
          </NavLink>
        </nav>
      </header>
      <main className="app-main">
        <Outlet />
      </main>
    </div>
  );
}
