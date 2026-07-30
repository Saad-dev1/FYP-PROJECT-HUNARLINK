namespace HunarLink.Application.Features.Auth.DTOs;

/// <summary>
/// Returned right after registration, before the account is verified.
/// The frontend uses <see cref="EmailOrPhone"/> to carry the user forward
/// into the OTP Verify screen without asking them to retype it.
/// </summary>
public class RegisterResponseDto
{
    public string EmailOrPhone { get; set; } = string.Empty;

    public string MaskedPhone { get; set; } = string.Empty;

    public DateTime OtpExpiresAtUtc { get; set; }

    /// <summary>Seconds the user must wait before "Resend code" is enabled again.</summary>
    public int ResendCooldownSeconds { get; set; }
}
