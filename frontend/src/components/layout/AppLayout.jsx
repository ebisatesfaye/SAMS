import { useEffect, useState } from 'react';
import { Outlet } from 'react-router-dom';
import { getAdminDashboard } from '../../features/admin/services/adminService';
import { getDepartmentHeadDashboard } from '../../features/department-head/services/departmentHeadService';
import { getInstructorDashboard } from '../../features/instructor/services/instructorService';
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
  const roles = user?.roles ?? [];
  const isAdmin = roles.includes(SYSTEM_ROLES.SYSTEM_ADMINISTRATOR);
  const isDeptHead = !isAdmin && roles.includes(SYSTEM_ROLES.DEPARTMENT_HEAD);
  const isInstructor = !isAdmin && !isDeptHead && roles.includes(SYSTEM_ROLES.INSTRUCTOR);

  useEffect(() => {
    if (!isAdmin && !isDeptHead && !isInstructor) return;
    let active = true;

    const loader = isAdmin
      ? getAdminDashboard
      : isDeptHead
        ? getDepartmentHeadDashboard
        : getInstructorDashboard;

    loader()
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
  }, [isAdmin, isDeptHead, isInstructor]);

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
