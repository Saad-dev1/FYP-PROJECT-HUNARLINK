namespace HunarLink.Shared.Constants;

/// <summary>
/// String role names as stored by ASP.NET Core Identity and used in
/// [Authorize(Roles = ...)] attributes. Keep in sync with Domain.Enums.UserRole.
/// </summary>
public static class RoleConstants
{
    /// <summary>Every normal account. Requesting and providing are things a Member does, not account types.</summary>
    public const string Member = "Member";
    public const string Admin = "Admin";
}
