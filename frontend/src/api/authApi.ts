import { httpClient } from "./httpClient";
import type {
  ApiResponse,
  ForgotPasswordRequest,
  ForgotPasswordResponse,
  LoginRequest,
  LoginResponse,
  RegisterRequest,
  RegisterResponse,
  ResendOtpRequest,
  ResendOtpResponse,
  ResetPasswordRequest,
  VerifyOtpRequest,
} from "../types/auth";

export async function login(request: LoginRequest): Promise<LoginResponse> {
  const response = await httpClient.post<ApiResponse<LoginResponse>>("/auth/login", request);

  // Backend always returns a 2xx with success: true on the happy path;
  // failures come back as non-2xx and are handled by extractErrorMessage.
  return response.data.data as LoginResponse;
}

export async function register(request: RegisterRequest): Promise<RegisterResponse> {
  const response = await httpClient.post<ApiResponse<RegisterResponse>>("/auth/register", request);
  return response.data.data as RegisterResponse;
}

/** Verifying the OTP also logs the user in (backend issues a token immediately). */
export async function verifyOtp(request: VerifyOtpRequest): Promise<LoginResponse> {
  const response = await httpClient.post<ApiResponse<LoginResponse>>("/auth/verify-otp", request);
  return response.data.data as LoginResponse;
}

export async function resendOtp(request: ResendOtpRequest): Promise<ResendOtpResponse> {
  const response = await httpClient.post<ApiResponse<ResendOtpResponse>>("/auth/resend-otp", request);
  return response.data.data as ResendOtpResponse;
}

/** Requests a 4-digit password-reset code. Always resolves on a 2xx, even if the account doesn't exist. */
export async function forgotPassword(request: ForgotPasswordRequest): Promise<ForgotPasswordResponse> {
  const response = await httpClient.post<ApiResponse<ForgotPasswordResponse>>("/auth/forgot-password", request);
  return response.data.data as ForgotPasswordResponse;
}

/** Confirms the reset code and sets a new password. Does not log the user in — they sign in afterwards. */
export async function resetPassword(request: ResetPasswordRequest): Promise<void> {
  await httpClient.post<ApiResponse<null>>("/auth/reset-password", request);
}
