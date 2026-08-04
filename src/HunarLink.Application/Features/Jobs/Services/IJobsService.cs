using HunarLink.Application.Features.Jobs.DTOs;

namespace HunarLink.Application.Features.Jobs.Services;

public interface IJobsService
{
    /// <summary>The caller's Active / Bids sent / Completed work, role-aware (SRS FR-4/FR-6, wireframe w-myjobs).</summary>
    Task<MyJobsDto> GetMyJobsAsync(Guid userId, string role, CancellationToken cancellationToken = default);

    /// <summary>Withdraws one of the caller's still-open bids (My Jobs "Bids sent" → Withdraw).</summary>
    Task WithdrawBidAsync(Guid bidId, Guid providerId, CancellationToken cancellationToken = default);
}
