using HunarLink.Application.Features.ProviderProfile.DTOs;

namespace HunarLink.Application.Features.ProviderProfile.Services;

public interface IProviderProfileService
{
    /// <summary>Reputation, skills and review history for a provider (SRS FR-2/FR-9, wireframe w-provider).</summary>
    Task<ProviderProfileDto> GetProfileAsync(Guid providerId, CancellationToken cancellationToken = default);
}
