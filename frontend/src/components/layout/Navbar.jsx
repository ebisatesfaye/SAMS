import { NavIcon } from '../common/NavIcons';

export default function Navbar({ isSidebarOpen, isSidebarCollapsed, onToggleSidebar }) {
  const formattedDate = new Date().toLocaleDateString('en-US', {
    month: 'short',
    day: 'numeric',
    year: 'numeric',
  });

  return (
    <header className="app-topbar">
      <div className="topbar-left">
        <button
          type="button"
          className="menu-toggle"
          onClick={onToggleSidebar}
          aria-label="Toggle navigation menu"
          aria-expanded={isSidebarOpen || !isSidebarCollapsed}
          title={isSidebarCollapsed ? 'Expand sidebar' : 'Collapse sidebar'}
        >
          <NavIcon name="menu" size={18} />
        </button>
      </div>

      <div className="topbar-right">
        <div className="date-pill">
          <NavIcon name="calendar" size={16} />
          <span>{formattedDate}</span>
        </div>
      </div>
    </header>
  );
}
