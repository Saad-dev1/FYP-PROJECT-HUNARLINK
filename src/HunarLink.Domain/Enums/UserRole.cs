namespace HunarLink.Domain.Enums;

/// <summary>
/// Platform roles. A single user can act as Requester and Provider at once
/// (see SRS 2.3 "Intended Users" — Requester/Provider are not mutually
/// exclusive); Admin is a distinct, separately-provisioned role.
/// </summary>
public enum UserRole
{
    Requester = 0,
    Provider = 1,
    Admin = 2
}
