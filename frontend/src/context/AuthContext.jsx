import { createContext, useCallback, useEffect, useState } from 'react';
import { TOKEN_STORAGE_KEY } from '../services/apiClient';
import { fetchCurrentUser, loginUser } from '../features/authentication/services/authService';

export const AuthContext = createContext(null);

const USER_STORAGE_KEY = 'sams_user_profile';

function normalizeUserProfile(profile) {
  if (!profile) return null;
  return {
    ...profile,
    roles: (profile.roles ?? []).map((role) => (typeof role === 'string' ? role : role.roleName)),
  };
}

export function AuthProvider({ children }) {
  const [user, setUser] = useState(() => {
    try {
      const saved = localStorage.getItem(USER_STORAGE_KEY);
      return saved ? normalizeUserProfile(JSON.parse(saved)) : null;
    } catch {
      return null;
    }
  });
  const [isLoading, setIsLoading] = useState(false);

  const persistUser = useCallback((profile) => {
    const normalized = normalizeUserProfile(profile);
    if (normalized) {
      localStorage.setItem(USER_STORAGE_KEY, JSON.stringify(normalized));
    } else {
      localStorage.removeItem(USER_STORAGE_KEY);
    }
    setUser(normalized);
    return normalized;
  }, []);

  const logout = useCallback(() => {
    localStorage.removeItem(TOKEN_STORAGE_KEY);
    localStorage.removeItem(USER_STORAGE_KEY);
    setUser(null);
  }, []);

  useEffect(() => {
    const token = localStorage.getItem(TOKEN_STORAGE_KEY);
    if (!token || user) {
      return;
    }

    let cancelled = false;
    setIsLoading(true);
    fetchCurrentUser()
      .then((profile) => {
        if (!cancelled && profile) {
          persistUser(profile);
        }
      })
      .catch(() => {
        if (!cancelled) {
          logout();
        }
      })
      .finally(() => {
        if (!cancelled) {
          setIsLoading(false);
        }
      });

    return () => {
      cancelled = true;
    };
  }, [logout, persistUser, user]);

  const login = useCallback(
    async (credentials) => {
      setIsLoading(true);
      try {
        const response = await loginUser(credentials);
        const { accessToken, user: authenticatedUser } = response.data;
        localStorage.setItem(TOKEN_STORAGE_KEY, accessToken);
        return persistUser(authenticatedUser);
      } finally {
        setIsLoading(false);
      }
    },
    [persistUser],
  );

  return (
    <AuthContext.Provider
      value={{
        user,
        isAuthenticated: Boolean(user),
        isLoading,
        login,
        logout,
        updateStoredUser: persistUser,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
}
