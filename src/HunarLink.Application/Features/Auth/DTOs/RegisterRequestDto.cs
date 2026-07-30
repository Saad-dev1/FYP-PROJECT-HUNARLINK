namespace HunarLink.Application.Features.Auth.DTOs;

/// <summary>
/// Matches the Register screen fields exactly: full name, email, phone,
/// password, and primary role (SRS FR-1, UC-1). Registration does not log
/// the user in — it only creates an unverified account and sends an OTP;
/// <see cref="VerifyOtpRequestDto"/> completes the flow.
/// </summary>
public class RegisterRequestDto
{
    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    /// <summary>"Requester" or "Provider" — the role picked on the Register screen (SRS 2.3: a user can act as both later, but must pick a starting role now).</summary>
    public string Role { get; set; } = "Requester";
}
