using HunarLink.Domain.Entities;

namespace HunarLink.Application.Common.Interfaces;

/// <summary>
/// Read access to the admin-managed predefined lists (SRS 10.2) that populate
/// the Explore filter panel: skill categories and demo areas.
/// </summary>
public interface IReferenceDataRepository
{
    /// <summary>Active categories, ordered by name.</summary>
    Task<IReadOnlyList<Category>> GetActiveCategoriesAsync(CancellationToken cancellationToken = default);

    /// <summary>All predefined locations, ordered by area name.</summary>
    Task<IReadOnlyList<Location>> GetLocationsAsync(CancellationToken cancellationToken = default);
}
