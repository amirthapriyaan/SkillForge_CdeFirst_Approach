import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import { authApi } from '../api/authApi';
import { appConfig } from '../config';

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
  const [user, setUser] = useState(() => {
    try { return JSON.parse(sessionStorage.getItem(appConfig.sessionUserKey) || 'null'); }
    catch { return null; }
  });
  const [token, setToken] = useState(() => sessionStorage.getItem(appConfig.sessionTokenKey));
  const [loading, setLoading] = useState(() => Boolean(sessionStorage.getItem(appConfig.sessionTokenKey)));

  const clearSession = useCallback(() => {
    sessionStorage.removeItem(appConfig.sessionTokenKey);
    sessionStorage.removeItem(appConfig.sessionUserKey);
    setToken(null);
    setUser(null);
  }, []);

  useEffect(() => {
    const onExpired = () => clearSession();
    window.addEventListener('skillforge:session-expired', onExpired);
    return () => window.removeEventListener('skillforge:session-expired', onExpired);
  }, [clearSession]);

  useEffect(() => {
    let active = true;
    async function restore() {
      if (!token) { setLoading(false); return; }
      try {
        const current = await authApi.me();
        if (!active) return;
        setUser(current);
        sessionStorage.setItem(appConfig.sessionUserKey, JSON.stringify(current));
      } catch {
        if (active) clearSession();
      } finally {
        if (active) setLoading(false);
      }
    }
    restore();
    return () => { active = false; };
  }, []); // Restore once per application mount.

  const login = useCallback(async (credentials) => {
    const result = await authApi.login(credentials);
    sessionStorage.setItem(appConfig.sessionTokenKey, result.accessToken);
    sessionStorage.setItem(appConfig.sessionUserKey, JSON.stringify(result.user));
    setToken(result.accessToken);
    setUser(result.user);
    return result.user;
  }, []);

  const register = useCallback((payload) => authApi.register(payload), []);
  const logout = useCallback(() => clearSession(), [clearSession]);
  const value = useMemo(() => ({
    user, token, loading, login, register, logout,
    isAuthenticated: Boolean(token && user), role: user?.role || '',
  }), [user, token, loading, login, register, logout]);

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const context = useContext(AuthContext);
  if (!context) throw new Error('useAuth must be used inside AuthProvider');
  return context;
}
