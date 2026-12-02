namespace HunarLink.Domain.Enums;

/// <summary>
/// Account types. Every normal user is a <see cref="Member"/> and can both
/// request services and provide them (SRS 2.3: Requester/Provider are not
/// mutually exclusive): what a person does on a given job is Requester or
/// Provider, and offering services is a matter of having a skill profile
/// (FR-2), not an account type. Admin is a distinct, separately-provisioned
/// role and is never self-registered.
/// </summary>
public enum UserRole
{
    Member = 0,
    Admin = 1
}
