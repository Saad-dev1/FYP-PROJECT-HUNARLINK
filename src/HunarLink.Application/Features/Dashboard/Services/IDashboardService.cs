using HunarLink.Application.Features.Dashboard.DTOs;

namespace HunarLink.Application.Features.Dashboard.Services;

public interface IDashboardService
{
    /// <summary>
    /// Builds the role-appropriate dashboard for the authenticated user
    /// (SRS UC-2: role-based dashboard). <paramref name="role"/> comes from the
    /// verified JWT, so no extra trust decision is made here.
    /// </summary>
    Task<DashboardResponseDto> GetDashboardAsync(Guid userId, string role, CancellationToken cancellationToken = default);
}
