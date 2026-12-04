using HunarLink.Application.Common.Interfaces;
using HunarLink.Application.Features.Explore.DTOs;

namespace HunarLink.Application.Features.Explore.Services;

public class ExploreService : IExploreService
{
    private readonly IServiceRequestRepository _serviceRequestRepository;
    private readonly IReferenceDataRepository _referenceDataRepository;

    public ExploreService(
        IServiceRequestRepository serviceRequestRepository,
        IReferenceDataRepository referenceDataRepository)
    {
        _serviceRequestRepository = serviceRequestRepository;
        _referenceDataRepository = referenceDataRepository;
    }

    public async Task<ExploreFiltersDto> GetFiltersAsync(CancellationToken cancellationToken = default)
    {
        var categories = await _referenceDataRepository.GetActiveCategoriesAsync(cancellationToken);
        var locations = await _referenceDataRepository.GetLocationsAsync(cancellationToken);

        return new ExploreFiltersDto
        {
            Categories = categories
                .Select(c => new CategoryOptionDto { Id = c.Id, Name = c.Name })
                .ToList(),
            Locations = locations
                .Select(l => new LocationOptionDto { Id = l.Id, AreaName = l.AreaName, City = l.City })
                .ToList()
        };
    }

    public async Task<List<ExploreRequestDto>> GetOpenRequestsAsync(
        Guid currentUserId,
        Guid? locationId,
        Guid? categoryId,
        decimal? maxCredits,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var requests = await _serviceRequestRepository.GetOpenRequestsAsync(
            locationId, categoryId, maxCredits, search, currentUserId, cancellationToken);

        return requests.Select(r => new ExploreRequestDto
        {
            Id = r.Id,
            Title = r.Title,
            Description = r.Description,
            CategoryId = r.CategoryId,
            Category = r.Category?.Name ?? string.Empty,
            LocationId = r.LocationId,
            Area = r.Location?.AreaName ?? string.Empty,
            CreditBudget = r.CreditBudget,
            ServiceMode = r.ServiceMode.ToString(),
            BidCount = r.Bids.Count,
            RequesterName = r.Requester?.FullName ?? string.Empty,
            MyBidAmount = r.Bids.FirstOrDefault(b => b.ProviderId == currentUserId)?.CreditAmount,
            CreatedAtUtc = r.CreatedAtUtc
        }).ToList();
    }
}
