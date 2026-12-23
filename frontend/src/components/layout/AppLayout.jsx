import { useEffect, useState } from 'react';
import { Outlet } from 'react-router-dom';
import { useNotification } from '../../hooks/useNotification';
import AlertBanner from '../common/AlertBanner';
import Footer from './Footer';
import Navbar from './Navbar';
import Sidebar from './Sidebar';

const MOBILE_BREAKPOINT = 860;

export default function AppLayout() {
  const [sidebarOpen, setSidebarOpen] = useState(false);
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false);
  const { notification, clearNotification } = useNotification();

  useEffect(() => {
    const handleResize = () => {
      if (window.innerWidth > MOBILE_BREAKPOINT) {
        setSidebarOpen(false);
      }
    };
    window.addEventListener('resize', handleResize);
    return () => window.removeEventListener('resize', handleResize);
  }, []);

  const handleToggleSidebar = () => {
    if (window.innerWidth <= MOBILE_BREAKPOINT) {
      setSidebarOpen((prev) => !prev);
    } else {
      setSidebarCollapsed((prev) => !prev);
    }
  };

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
          isSidebarOpen={sidebarOpen}
          isSidebarCollapsed={sidebarCollapsed}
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
