/** Mirrors HunarLink.Application.Features.Auth.DTOs.LoginRequestDto */
export interface LoginRequest {
  emailOrPhone: string;
  password: string;
  keepMeSignedIn: boolean;
}

/** Mirrors HunarLink.Application.Features.Auth.DTOs.UserDto */
/**
 * Account type. Every normal user is a "Member" who can both request and
 * provide services; "Admin" is provisioned separately.
 */
export type UserRole = "Member" | "Admin";

export interface AuthUser {
  id: string;
  fullName: string;
  email: string;
  role: UserRole;
}

/** Mirrors HunarLink.Application.Features.Auth.DTOs.LoginResponseDto */
export interface LoginResponse {
  accessToken: string;
  expiresAtUtc: string;
  user: AuthUser;
}

/** Mirrors HunarLink.Shared.Wrappers.ApiResponse<T> */
export interface ApiResponse<T> {
  success: boolean;
  data: T | null;
  message: string | null;
  errors: string[];
}

/** Mirrors HunarLink.Application.Features.Auth.DTOs.RegisterRequestDto */
export interface RegisterRequest {
  fullName: string;
  email: string;
  phone: string;
  password: string;
}

/** Mirrors HunarLink.Application.Features.Auth.DTOs.RegisterResponseDto */
export interface RegisterResponse {
  emailOrPhone: string;
  maskedPhone: string;
  otpExpiresAtUtc: string;
  resendCooldownSeconds: number;
}

/** Mirrors HunarLink.Application.Features.Auth.DTOs.VerifyOtpRequestDto */
export interface VerifyOtpRequest {
  emailOrPhone: string;
  code: string;
}

/** Mirrors HunarLink.Application.Features.Auth.DTOs.ResendOtpRequestDto / ResendOtpResponseDto */
export interface ResendOtpRequest {
  emailOrPhone: string;
}

export interface ResendOtpResponse {
  otpExpiresAtUtc: string;
  resendCooldownSeconds: number;
}

/** Mirrors HunarLink.Application.Features.Auth.DTOs.ForgotPasswordRequestDto */
export interface ForgotPasswordRequest {
  emailOrPhone: string;
}

/** Mirrors HunarLink.Application.Features.Auth.DTOs.ForgotPasswordResponseDto */
export interface ForgotPasswordResponse {
  emailOrPhone: string;
  maskedTarget: string;
  otpExpiresAtUtc: string;
  resendCooldownSeconds: number;
}

/** Mirrors HunarLink.Application.Features.Auth.DTOs.ResetPasswordRequestDto */
export interface ResetPasswordRequest {
  emailOrPhone: string;
  code: string;
  newPassword: string;
}
