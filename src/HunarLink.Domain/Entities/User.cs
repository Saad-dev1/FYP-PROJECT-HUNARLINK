using HunarLink.Domain.Common;
using HunarLink.Domain.Enums;

namespace HunarLink.Domain.Entities;

/// <summary>
/// A registered platform user. Every Member can both request and provide
/// services (SRS 2.3); Admin is provisioned separately and never
/// self-registered.
/// </summary>
public class User : BaseEntity
{
    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? Phone { get; set; }

    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.Member;

    /// <summary>Short "about me" shown on the member's profile. Optional.</summary>
    public string? Bio { get; set; }

    public bool IsEmailVerified { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Current OTP code sent to this user (SRS UC-1: "System sends OTP").
    /// Null once verified or if no OTP has been requested yet. Stored in
    /// plaintext deliberately — this is a demo-scope 4-digit code with a
    /// short expiry, not a credential; hashing it would add ceremony
    /// without a real security benefit here.
    /// </summary>
    public string? OtpCode { get; set; }

    /// <summary>UTC instant the current <see cref="OtpCode"/> stops being valid.</summary>
    public DateTime? OtpExpiresAtUtc { get; set; }

    /// <summary>UTC instant the current <see cref="OtpCode"/> was (re)sent — drives the resend cooldown.</summary>
    public DateTime? OtpSentAtUtc { get; set; }

    /// <summary>
    /// When the one-time welcome credits were granted (cold-start handling).
    /// Null until the account is first verified; once set, never granted again.
    /// </summary>
    public DateTime? WelcomeCreditsGrantedAtUtc { get; set; }

    public Guid? DefaultLocationId { get; set; }
    public Location? DefaultLocation { get; set; }

    public Wallet? Wallet { get; set; }

    public ICollection<SkillProfile> SkillProfiles { get; set; } = new List<SkillProfile>();
    public ICollection<ServiceRequest> PostedRequests { get; set; } = new List<ServiceRequest>();
    public ICollection<Bid> SubmittedBids { get; set; } = new List<Bid>();
}
