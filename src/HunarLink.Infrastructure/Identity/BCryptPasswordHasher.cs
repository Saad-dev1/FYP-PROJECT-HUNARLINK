using HunarLink.Application.Common.Interfaces;

namespace HunarLink.Infrastructure.Identity;

/// <summary>BCrypt implementation, chosen over ASP.NET Core Identity's PasswordHasher so User
/// stays a plain Domain entity with no dependency on Identity's generic base classes.</summary>
public class BCryptPasswordHasher : IPasswordHasher
{
    public string Hash(string plainTextPassword) => BCrypt.Net.BCrypt.HashPassword(plainTextPassword);

    public bool Verify(string plainTextPassword, string hash) =>
        BCrypt.Net.BCrypt.Verify(plainTextPassword, hash);
}
