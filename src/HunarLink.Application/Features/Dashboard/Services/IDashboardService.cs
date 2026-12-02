using HunarLink.Application.Features.Dashboard.DTOs;

namespace HunarLink.Application.Features.Dashboard.Services;

public interface IDashboardService
{
    /// <summary>
    /// Builds the dashboard for the authenticated user. Every member both
    /// requests and provides, so it covers their posted requests and the work
    /// assigned to them in one response.
    /// </summary>
    Task<DashboardResponseDto> GetDashboardAsync(Guid userId, CancellationToken cancellationToken = default);
}
