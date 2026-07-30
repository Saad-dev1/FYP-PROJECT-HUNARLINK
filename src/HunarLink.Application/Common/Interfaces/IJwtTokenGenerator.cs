using HunarLink.Domain.Entities;

namespace HunarLink.Application.Common.Interfaces;

public interface IJwtTokenGenerator
{
    /// <summary>Issues a signed access token for the given user, plus its UTC expiry.</summary>
    (string Token, DateTime ExpiresAtUtc) GenerateToken(User user);
}
