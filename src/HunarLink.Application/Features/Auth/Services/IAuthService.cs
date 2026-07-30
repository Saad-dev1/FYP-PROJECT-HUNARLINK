using HunarLink.Application.Features.Auth.DTOs;

namespace HunarLink.Application.Features.Auth.Services;

public interface IAuthService
{
    /// <summary>
    /// Validates credentials and issues an access token. Throws
    /// <see cref="HunarLink.Shared.Exceptions.UnauthorizedAppException"/> on
    /// bad credentials or an inactive/unverified account — the controller
    /// never inspects domain state directly.
    /// </summary>
    Task<LoginResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates an unverified account and sends an OTP (SRS UC-1 main flow
    /// steps 1-3). Throws <see cref="HunarLink.Shared.Exceptions.ConflictAppException"/>
    /// if the email or phone is already registered.
    /// </summary>
    Task<RegisterResponseDto> RegisterAsync(RegisterRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Confirms the OTP and, on success, marks the account verified and logs
    /// the user straight in — completing UC-1 and immediately satisfying
    /// UC-2 in one step, matching the wireframe's "Verify &amp; continue" CTA.
    /// Throws <see cref="HunarLink.Shared.Exceptions.UnauthorizedAppException"/>
    /// on a wrong or expired code.
    /// </summary>
    Task<LoginResponseDto> VerifyOtpAsync(VerifyOtpRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>Issues a fresh OTP for an unverified account, subject to a resend cooldown.</summary>
    Task<ResendOtpResponseDto> ResendOtpAsync(ResendOtpRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends a 4-digit password-reset code to an existing account (SRS FR-1,
    /// wireframe w-forgot). Returns an identical response shape whether or not
    /// the account exists, so the endpoint can't be used to enumerate accounts.
    /// </summary>
    Task<ForgotPasswordResponseDto> ForgotPasswordAsync(ForgotPasswordRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Confirms the reset code and sets the new password. Does not log the user
    /// in — on success the frontend sends them to Login to sign in fresh. Throws
    /// <see cref="HunarLink.Shared.Exceptions.UnauthorizedAppException"/> on a
    /// wrong or expired code.
    /// </summary>
    Task ResetPasswordAsync(ResetPasswordRequestDto request, CancellationToken cancellationToken = default);
}
