import { useEffect, useState } from 'react';
import { Outlet } from 'react-router-dom';
import { getAdminDashboard } from '../../features/admin/services/adminService';
import { useAuth } from '../../hooks/useAuth';
import { useNotification } from '../../hooks/useNotification';
import { SYSTEM_ROLES } from '../../utils/roles';
import AlertBanner from '../common/AlertBanner';
import Footer from './Footer';
import Navbar from './Navbar';
import Sidebar from './Sidebar';

export default function AppLayout() {
  const [sidebarOpen, setSidebarOpen] = useState(false);
  const [systemNotifications, setSystemNotifications] = useState([]);
  const { user } = useAuth();
  const { notification, clearNotification } = useNotification();
  const isAdmin = (user?.roles ?? []).includes(SYSTEM_ROLES.SYSTEM_ADMINISTRATOR);

  useEffect(() => {
    if (!isAdmin) return;
    let active = true;
    getAdminDashboard()
      .then((data) => {
        if (active && data?.notifications) {
          setSystemNotifications(data.notifications);
        }
      })
      .catch(() => {
        // Non-fatal in topbar
      });

    return () => {
      active = false;
    };
  }, [isAdmin]);

  return (
    <div className="app-shell">
      <Sidebar isOpen={sidebarOpen} onClose={() => setSidebarOpen(false)} />
      <div className="app-workspace">
        <Navbar
          onToggleSidebar={() => setSidebarOpen((prev) => !prev)}
          notifications={systemNotifications}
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
