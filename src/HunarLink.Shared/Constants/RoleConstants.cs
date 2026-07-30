namespace HunarLink.Shared.Constants;

/// <summary>
/// String role names as stored by ASP.NET Core Identity and used in
/// [Authorize(Roles = ...)] attributes. Keep in sync with Domain.Enums.UserRole.
/// </summary>
public static class RoleConstants
{
    public const string Requester = "Requester";
    public const string Provider = "Provider";
    public const string Admin = "Admin";
}
