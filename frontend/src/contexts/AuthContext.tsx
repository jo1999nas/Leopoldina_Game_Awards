import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from 'react';
import { apiRequest, refreshCsrfToken } from '../services/api';
import type { UserResponse } from '../types/api';

interface AuthContextValue {
  user: UserResponse | null;
  isLoading: boolean;
  isAdmin: boolean;
  login: (email: string, password: string) => Promise<UserResponse>;
  register: (userName: string, email: string, password: string) => Promise<UserResponse>;
  logout: () => Promise<void>;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<UserResponse | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    apiRequest<UserResponse>('/api/auth/me')
      .then(setUser)
      .catch(() => setUser(null))
      .finally(() => {
        refreshCsrfToken().catch(() => {});
        setIsLoading(false);
      });
  }, []);

  const login = useCallback(async (email: string, password: string) => {
    const logged = await apiRequest<UserResponse>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify({ email, password }),
    });
    setUser(logged);
    await refreshCsrfToken();
    return logged;
  }, []);

  const register = useCallback(async (userName: string, email: string, password: string) => {
    const created = await apiRequest<UserResponse>('/api/auth/register', {
      method: 'POST',
      body: JSON.stringify({ userName, email, password }),
    });
    setUser(created);
    await refreshCsrfToken();
    return created;
  }, []);

  const logout = useCallback(async () => {
    await apiRequest<void>('/api/auth/logout', { method: 'POST' });
    setUser(null);
    await refreshCsrfToken();
  }, []);

  const isAdmin = user?.roles.includes('Admin') ?? false;

  return (
    <AuthContext.Provider value={{ user, isLoading, isAdmin, login, register, logout }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth deve ser usado dentro de AuthProvider');
  return ctx;
}