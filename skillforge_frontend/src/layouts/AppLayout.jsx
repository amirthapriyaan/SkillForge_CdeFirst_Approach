import { useMemo, useState } from 'react';
import { BookOpen, ChevronRight, GraduationCap, LayoutDashboard, LogOut, Menu, Moon, PanelLeftClose, PanelLeftOpen, ShieldCheck, Sun, UserRound, X } from 'lucide-react';
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';
import Avatar from '../components/Avatar';

const navigation = {
  Student: [{ to: '/dashboard', label: 'Overview', icon: LayoutDashboard }, { to: '/courses', label: 'Explore courses', icon: BookOpen }, { to: '/profile', label: 'My profile', icon: UserRound }],
  Teacher: [{ to: '/dashboard', label: 'Overview', icon: LayoutDashboard }, { to: '/courses', label: 'Course library', icon: BookOpen }, { to: '/courses/new', label: 'Create a course', icon: GraduationCap }, { to: '/profile', label: 'My profile', icon: UserRound }],
  Admin: [{ to: '/dashboard', label: 'Overview', icon: LayoutDashboard }, { to: '/admin/teachers', label: 'Teacher approvals', icon: ShieldCheck }, { to: '/profile', label: 'My profile', icon: UserRound }],
};

export default function AppLayout({ theme, onToggleTheme }) {
  const { user, role, logout } = useAuth();
  const [mobileOpen, setMobileOpen] = useState(false);
  const [collapsed, setCollapsed] = useState(false);
  const navigate = useNavigate();
  const location = useLocation();
  const nav = navigation[role] || [];
  const current = useMemo(() => [...nav].reverse().find((item) => location.pathname === item.to || (item.to !== '/dashboard' && location.pathname.startsWith(`${item.to}/`)))?.label || 'Overview', [location.pathname, nav]);
  const signOut = () => { logout(); navigate('/login', { replace: true }); };

  return <div className={`app-shell ${collapsed ? 'sidebar-collapsed' : ''}`}>
    {mobileOpen && <button className="mobile-scrim" aria-label="Close navigation" onClick={() => setMobileOpen(false)} />}
    <aside className={`sidebar ${mobileOpen ? 'sidebar-open' : ''}`}>
      <div className="brand-row"><img className="brand-logo" src="/assets/skillforge-logo.svg" alt="SkillForge — Learn with purpose" /><button className="mobile-close icon-button" onClick={() => setMobileOpen(false)} aria-label="Close menu"><X size={18} /></button></div>
      <div className="workspace-caption">WORKSPACE</div>
      <nav className="side-nav" aria-label="Main navigation">{nav.map(({ to, label, icon: Icon }) => <NavLink key={to} to={to} end={to === '/dashboard' || to === '/courses'} title={collapsed ? label : undefined} onClick={() => setMobileOpen(false)} className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}><Icon size={19} /><span>{label}</span>{label === 'Teacher approvals' && <span className="nav-indicator" />}</NavLink>)}</nav>
      <div className="sidebar-spacer" />
      <div className="sidebar-promo"><span className="promo-mark">✳</span><strong>Make progress visible.</strong><p>Keep your learning and teaching work moving forward.</p></div>
      <button className="nav-link signout-link" onClick={signOut}><LogOut size={18} /><span>Sign out</span></button>
      <div className="sidebar-version">SKILLFORGE <span>·</span> COURSE MANAGEMENT</div>
    </aside>
    <main className="main-area">
      <header className="topbar"><div className="topbar-left"><button className="mobile-menu icon-button" onClick={() => setMobileOpen(true)} aria-label="Open navigation"><Menu size={19} /></button><button className="collapse-button icon-button" onClick={() => setCollapsed((value) => !value)} aria-label={collapsed ? 'Expand sidebar' : 'Collapse sidebar'} title={collapsed ? 'Expand sidebar' : 'Collapse sidebar'}>{collapsed ? <PanelLeftOpen size={18} /> : <PanelLeftClose size={18} />}</button><div className="breadcrumb"><span>Workspace</span><ChevronRight size={14} /><strong>{current}</strong></div><nav className="top-nav" aria-label="Quick navigation">{(role === 'Admin' ? [{ to: '/dashboard', label: 'Overview', end: true }, { to: '/admin/teachers', label: 'Teacher approvals', end: false }] : [{ to: '/dashboard', label: 'Overview', end: true }, { to: '/courses', label: role === 'Teacher' ? 'Courses' : 'Explore courses', end: false }]).map((item) => <NavLink key={item.to} to={item.to} end={item.end} className={({ isActive }) => isActive ? 'selected' : ''}>{item.label}</NavLink>)}</nav></div><div className="topbar-actions"><span className={`role-chip role-${String(role || '').toLowerCase()}`}>{role}</span><button className="icon-button theme-toggle" onClick={onToggleTheme} aria-label={`Switch to ${theme === 'dark' ? 'light' : 'dark'} theme`} title={`Switch to ${theme === 'dark' ? 'light' : 'dark'} theme`}>{theme === 'dark' ? <Sun size={18} /> : <Moon size={18} />}</button><div className="top-user"><Avatar name={user?.fullName} size="sm" /><div className="top-user-copy"><strong>{user?.fullName || 'Member'}</strong><span>{user?.email || role}</span></div></div></div></header>
      <div className="page-content"><Outlet /></div>
      <footer className="app-footer"><span>© {new Date().getFullYear()} SkillForge</span><span>Built for better learning experiences</span></footer>
    </main>
  </div>;
}
