const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || "http://localhost:5076";

const LOGGED_IN_FLAG = "isLoggedIn";

export const authService = {
  async register(email: string, password: string): Promise<void> {
    const res = await fetch(`${API_BASE_URL}/api/auth/register`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      credentials: "include",
      body: JSON.stringify({ email, password }),
    });
    if (!res.ok) {
      const text = await res.text();
      throw new Error(text || "Registration failed");
    }
    localStorage.setItem(LOGGED_IN_FLAG, "true");
  },

  async login(email: string, password: string): Promise<void> {
    const res = await fetch(`${API_BASE_URL}/api/auth/login`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      credentials: "include",
      body: JSON.stringify({ email, password }),
    });
    if (!res.ok) {
      if (res.status === 401) throw new Error("Invalid email or password");
      const text = await res.text();
      throw new Error(text || "Login failed");
    }
    localStorage.setItem(LOGGED_IN_FLAG, "true");
  },

  async logout(): Promise<void> {
    try {
      await fetch(`${API_BASE_URL}/api/auth/logout`, {
        method: "POST",
        credentials: "include",
      });
    } finally {
      localStorage.removeItem(LOGGED_IN_FLAG);
    }
  },

  /**
   * Optimistic UI hint based on a non-sensitive flag — NOT a token.
   * Real authentication is enforced server-side via the HttpOnly cookie.
   */
  hasSessionHint(): boolean {
    return localStorage.getItem(LOGGED_IN_FLAG) === "true";
  },

  /**
   * Verifies the HttpOnly cookie session by hitting a protected endpoint.
   * Returns true if the server accepts the cookie (200), false otherwise.
   */
  async verifySession(): Promise<boolean> {
    try {
      const res = await fetch(`${API_BASE_URL}/api/profile`, {
        credentials: "include",
      });
      if (res.ok) return true;
      if (res.status === 401) {
        localStorage.removeItem(LOGGED_IN_FLAG);
      }
      return false;
    } catch {
      return false;
    }
  },
};
