namespace HunarLink.Application.Features.Auth.DTOs;

public class LoginResponseDto
{
    public string AccessToken { get; set; } = string.Empty;

    public DateTime ExpiresAtUtc { get; set; }

    public UserDto User { get; set; } = new();
}

/// <summary>
/// Minimal user info the frontend needs immediately after login (SRS UC-2:
/// "User is authenticated and redirected to role-based dashboard").
/// </summary>
public class UserDto
{
    public Guid Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    /// <summary>"Requester" | "Provider" | "Admin" — drives the frontend redirect.</summary>
    public string Role { get; set; } = string.Empty;
}
