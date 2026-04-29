import { createContext, useContext, useEffect, useState, useCallback, type ReactNode } from "react";
import { authService } from "@/services/authService";

interface AuthState {
  isAuthenticated: boolean;
  isInitializing: boolean;
}

interface AuthContextType extends AuthState {
  login: (email: string, password: string) => Promise<void>;
  register: (email: string, password: string) => Promise<void>;
  logout: () => Promise<void>;
}

const AuthContext = createContext<AuthContextType | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [state, setState] = useState<AuthState>(() => ({
    isAuthenticated: authService.hasSessionHint(),
    isInitializing: authService.hasSessionHint(),
  }));

  // Verify the cookie session on mount if we have an optimistic hint.
  useEffect(() => {
    let cancelled = false;
    if (!authService.hasSessionHint()) {
      setState({ isAuthenticated: false, isInitializing: false });
      return;
    }
    (async () => {
      const ok = await authService.verifySession();
      if (cancelled) return;
      setState({ isAuthenticated: ok, isInitializing: false });
    })();
    return () => {
      cancelled = true;
    };
  }, []);

  const login = useCallback(async (email: string, password: string) => {
    await authService.login(email, password);
    setState({ isAuthenticated: true, isInitializing: false });
  }, []);

  const register = useCallback(async (email: string, password: string) => {
    await authService.register(email, password);
    setState({ isAuthenticated: true, isInitializing: false });
  }, []);

  const logout = useCallback(async () => {
    await authService.logout();
    setState({ isAuthenticated: false, isInitializing: false });
  }, []);

  return (
    <AuthContext.Provider value={{ ...state, login, register, logout }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error("useAuth must be used within AuthProvider");
  return ctx;
}
