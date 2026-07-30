namespace HunarLink.Application.Features.Auth.DTOs;

/// <summary>
/// Matches the Login screen fields exactly: "Email or phone" + password +
/// "Keep me signed in" (SRS FR-1, UC-2).
/// </summary>
public class LoginRequestDto
{
    public string EmailOrPhone { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public bool KeepMeSignedIn { get; set; } = true;
}
