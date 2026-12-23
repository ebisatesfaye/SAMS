import { createContext, useCallback, useEffect, useState } from 'react';

export const NotificationContext = createContext(null);

const DEFAULT_AUTO_DISMISS_MS = 4000;

export function NotificationProvider({ children }) {
  const [notification, setNotification] = useState(null);

  const showNotification = useCallback((type, message, durationMs = DEFAULT_AUTO_DISMISS_MS) => {
    setNotification({ id: Date.now() + Math.random(), type, message, durationMs });
  }, []);

  const clearNotification = useCallback(() => {
    setNotification(null);
  }, []);

  useEffect(() => {
    if (!notification || !notification.durationMs || notification.durationMs <= 0) {
      return undefined;
    }

    const timer = setTimeout(() => {
      setNotification(null);
    }, notification.durationMs);

    return () => clearTimeout(timer);
  }, [notification]);

  return (
    <NotificationContext.Provider
      value={{
        notification,
        showNotification,
        clearNotification,
      }}
    >
      {children}
    </NotificationContext.Provider>
  );
}

