using HunarLink.Domain.Entities;

namespace HunarLink.Application.Common.Interfaces;

/// <summary>
/// Data access abstraction for <see cref="User"/>. The Application layer
/// depends only on this interface; HunarLink.Infrastructure supplies the
/// EF Core implementation, so Application/Domain stay free of any ORM
/// reference.
/// </summary>
public interface IUserRepository
{
    /// <summary>
    /// Looks a user up by whichever identifier they typed into the
    /// "Email or phone" field on the Login screen.
    /// </summary>
    Task<User?> GetByEmailOrPhoneAsync(string emailOrPhone, CancellationToken cancellationToken = default);

    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>A user with their DefaultLocation loaded, for the Provider Profile screen (area + "member since").</summary>
    Task<User?> GetProfileByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>True if a user already exists with this email, or (when provided) this phone (SRS UC-1 business rule: "Email/phone must be unique").</summary>
    Task<bool> ExistsWithEmailOrPhoneAsync(string email, string? phone, CancellationToken cancellationToken = default);

    /// <summary>Persists a newly registered user (with its Wallet already attached) and saves immediately.</summary>
    Task AddAsync(User user, CancellationToken cancellationToken = default);

    /// <summary>Persists changes to an already-tracked user (e.g. after OTP verification/resend).</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
