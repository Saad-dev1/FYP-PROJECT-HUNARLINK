import type { AuthUser } from "../types/auth";

const TOKEN_KEY = "hunarlink.accessToken";
const USER_KEY = "hunarlink.user";

/**
 * "Keep me signed in" checked -> persist to localStorage (survives tab close).
 * Unchecked -> sessionStorage only (cleared when the tab closes), which is
 * the honest behavior for that checkbox rather than ignoring it.
 */
export function storeSession(token: string, user: AuthUser, keepMeSignedIn: boolean) {
  const storage = keepMeSignedIn ? localStorage : sessionStorage;
  storage.setItem(TOKEN_KEY, token);
  storage.setItem(USER_KEY, JSON.stringify(user));
}

export function getStoredToken(): string | null {
  return localStorage.getItem(TOKEN_KEY) ?? sessionStorage.getItem(TOKEN_KEY);
}

export function getStoredUser(): AuthUser | null {
  const raw = localStorage.getItem(USER_KEY) ?? sessionStorage.getItem(USER_KEY);
  if (!raw) return null;
  try {
    return JSON.parse(raw) as AuthUser;
  } catch {
    return null;
  }
}

export function clearSession() {
  localStorage.removeItem(TOKEN_KEY);
  localStorage.removeItem(USER_KEY);
  sessionStorage.removeItem(TOKEN_KEY);
  sessionStorage.removeItem(USER_KEY);
}
