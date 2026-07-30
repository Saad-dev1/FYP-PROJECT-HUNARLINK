import { createContext, useContext, useMemo, useState, type ReactNode } from "react";
import type {
  AuthUser,
  ForgotPasswordResponse,
  LoginRequest,
  RegisterRequest,
  RegisterResponse,
  ResendOtpResponse,
  ResetPasswordRequest,
  VerifyOtpRequest,
} from "../types/auth";
import {
  forgotPassword as forgotPasswordRequest,
  login as loginRequest,
  register as registerRequest,
  resendOtp as resendOtpRequest,
  resetPassword as resetPasswordRequest,
  verifyOtp as verifyOtpRequest,
} from "../api/authApi";
import { clearSession, getStoredUser, storeSession } from "../utils/tokenStorage";

interface AuthContextValue {
  user: AuthUser | null;
  isAuthenticated: boolean;
  login: (request: LoginRequest) => Promise<AuthUser>;
  /** Creates an unverified account and sends an OTP. Does not log the user in yet. */
  register: (request: RegisterRequest) => Promise<RegisterResponse>;
  /** Confirms the OTP; the backend logs the user in as part of this call. */
  verifyOtp: (request: VerifyOtpRequest) => Promise<AuthUser>;
  resendOtp: (emailOrPhone: string) => Promise<ResendOtpResponse>;
  /** Requests a password-reset code. Does not sign the user in. */
  forgotPassword: (emailOrPhone: string) => Promise<ForgotPasswordResponse>;
  /** Confirms the reset code and sets a new password. Does not sign the user in. */
  resetPassword: (request: ResetPasswordRequest) => Promise<void>;
  logout: () => void;
}

const AuthContext = createContext<AuthContextValue | undefined>(undefined);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<AuthUser | null>(() => getStoredUser());

  const value = useMemo<AuthContextValue>(
    () => ({
      user,
      isAuthenticated: user !== null,
      login: async (request) => {
        const result = await loginRequest(request);
        storeSession(result.accessToken, result.user, request.keepMeSignedIn);
        setUser(result.user);
        return result.user;
      },
      register: (request) => registerRequest(request),
      verifyOtp: async (request) => {
        const result = await verifyOtpRequest(request);
        // Newly verified accounts stay signed in until the tab closes,
        // matching "Keep me signed in" unchecked's honest behavior on Login —
        // there's no such checkbox on this screen to ask the user about.
        storeSession(result.accessToken, result.user, false);
        setUser(result.user);
        return result.user;
      },
      resendOtp: (emailOrPhone) => resendOtpRequest({ emailOrPhone }),
      forgotPassword: (emailOrPhone) => forgotPasswordRequest({ emailOrPhone }),
      resetPassword: (request) => resetPasswordRequest(request),
      logout: () => {
        clearSession();
        setUser(null);
      },
    }),
    [user]
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error("useAuth must be used within an AuthProvider");
  }
  return context;
}

/** Maps a role to its dashboard route (SRS UC-2: "redirected to role-based dashboard"). */
export function dashboardPathForRole(role: AuthUser["role"]): string {
  switch (role) {
    case "Admin":
      return "/admin";
    case "Provider":
      return "/provider/dashboard";
    case "Requester":
    default:
      return "/dashboard";
  }
}
