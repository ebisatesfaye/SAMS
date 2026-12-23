import { NavIcon } from '../common/NavIcons';

export default function Navbar({ isExpanded, onToggleSidebar }) {
  const formattedDate = new Date().toLocaleDateString('en-US', {
    month: 'short',
    day: 'numeric',
    year: 'numeric',
  });

  const label = isExpanded ? 'Collapse navigation menu' : 'Expand navigation menu';

  return (
    <header className="app-topbar">
      <div className="topbar-left">
        <button
          type="button"
          className="menu-toggle"
          onClick={onToggleSidebar}
          aria-label={label}
          aria-expanded={isExpanded}
          aria-controls="sams-sidebar"
          title={label}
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
