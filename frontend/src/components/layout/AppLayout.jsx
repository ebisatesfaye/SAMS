import { useEffect, useState } from 'react';
import { Outlet } from 'react-router-dom';
import { useNotification } from '../../hooks/useNotification';
import AlertBanner from '../common/AlertBanner';
import Footer from './Footer';
import Navbar from './Navbar';
import Sidebar from './Sidebar';

const MOBILE_BREAKPOINT = 860;

export default function AppLayout() {
  const [isMobile, setIsMobile] = useState(() =>
    typeof window !== 'undefined' ? window.innerWidth <= MOBILE_BREAKPOINT : false
  );
  const [sidebarOpen, setSidebarOpen] = useState(false);
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false);
  const { notification, clearNotification } = useNotification();

  useEffect(() => {
    const handleResize = () => {
      const mobile = window.innerWidth <= MOBILE_BREAKPOINT;
      setIsMobile(mobile);
      if (!mobile) {
        setSidebarOpen(false);
      }
    };
    window.addEventListener('resize', handleResize);
    return () => window.removeEventListener('resize', handleResize);
  }, []);

  useEffect(() => {
    if (!sidebarOpen) {
      return undefined;
    }
    const handleKeyDown = (event) => {
      if (event.key === 'Escape') {
        setSidebarOpen(false);
      }
    };
    window.addEventListener('keydown', handleKeyDown);
    return () => window.removeEventListener('keydown', handleKeyDown);
  }, [sidebarOpen]);

  const handleToggleSidebar = () => {
    if (isMobile) {
      setSidebarOpen((prev) => !prev);
    } else {
      setSidebarCollapsed((prev) => !prev);
    }
  };

  const isSidebarExpanded = isMobile ? sidebarOpen : !sidebarCollapsed;

  return (
    <div className={`app-shell ${sidebarCollapsed ? 'sidebar-collapsed' : ''}`}>
      {sidebarOpen && (
        <div
          className="sidebar-backdrop"
          onClick={() => setSidebarOpen(false)}
          aria-hidden="true"
        />
      )}
      <Sidebar
        isOpen={sidebarOpen}
        isCollapsed={sidebarCollapsed}
        onClose={() => setSidebarOpen(false)}
      />
      <div className="app-workspace">
        <Navbar
          isExpanded={isSidebarExpanded}
          onToggleSidebar={handleToggleSidebar}
        />
        <main className="app-main">
          {notification && (
            <AlertBanner
              type={notification.type}
              message={notification.message}
              onClose={clearNotification}
            />
          )}
          <Outlet />
        </main>
        <Footer />
      </div>
    </div>
  );
}
