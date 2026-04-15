import { createContext, useContext, useState, useCallback, type ReactNode } from "react";
import { authService } from "@/services/authService";

interface AuthState {
  isAuthenticated: boolean;
  token: string | null;
}

interface AuthContextType extends AuthState {
  login: (email: string, password: string) => Promise<void>;
  register: (email: string, password: string) => Promise<void>;
  logout: () => void;
}

const AuthContext = createContext<AuthContextType | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [state, setState] = useState<AuthState>(() => ({
    isAuthenticated: authService.isAuthenticated(),
    token: authService.getToken(),
  }));

  const login = useCallback(async (email: string, password: string) => {
    const { token } = await authService.login(email, password);
    authService.setToken(token);
    setState({ isAuthenticated: true, token });
  }, []);

  const register = useCallback(async (email: string, password: string) => {
    const { token } = await authService.register(email, password);
    authService.setToken(token);
    setState({ isAuthenticated: true, token });
  }, []);

  const logout = useCallback(() => {
    authService.logout();
    setState({ isAuthenticated: false, token: null });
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
