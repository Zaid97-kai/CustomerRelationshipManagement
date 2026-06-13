import { createContext, useContext, useState, useCallback, ReactNode } from 'react';
import type { User } from '../types';

// Temporary credentials (replace with real auth later)
const TEMP_CREDENTIALS: Record<string, { password: string; role: User['role'] }> = {
  admin: { password: 'admin123', role: 'admin' },
  dev:   { password: 'dev123',   role: 'developer' },
};

interface AuthContextValue {
  user: User | null;
  isAuthenticated: boolean;
  login: (username: string, password: string) => Promise<void>;
  logout: () => void;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<User | null>(() => {
    const saved = sessionStorage.getItem('crm_user');
    return saved ? (JSON.parse(saved) as User) : null;
  });

  const login = useCallback(async (username: string, password: string) => {
    const entry = TEMP_CREDENTIALS[username.toLowerCase()];
    if (!entry || entry.password !== password) {
      throw new Error('Invalid username or password');
    }
    const u: User = { username, role: entry.role };
    sessionStorage.setItem('crm_user', JSON.stringify(u));
    setUser(u);
  }, []);

  const logout = useCallback(() => {
    sessionStorage.removeItem('crm_user');
    setUser(null);
  }, []);

  return (
    <AuthContext.Provider value={{ user, isAuthenticated: user !== null, login, logout }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used inside <AuthProvider>');
  return ctx;
}
