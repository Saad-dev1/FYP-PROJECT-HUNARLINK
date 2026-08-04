using HunarLink.Application.Common.Interfaces;
using HunarLink.Application.Features.ProviderProfile.DTOs;
using HunarLink.Shared.Exceptions;

namespace HunarLink.Application.Features.ProviderProfile.Services;

public class ProviderProfileService : IProviderProfileService
{
    private const int ReviewCount = 20;

    private readonly IUserRepository _userRepository;
    private readonly ISkillProfileRepository _skillProfileRepository;
    private readonly IRatingRepository _ratingRepository;
    private readonly IServiceRequestRepository _serviceRequestRepository;

    public ProviderProfileService(
        IUserRepository userRepository,
        ISkillProfileRepository skillProfileRepository,
        IRatingRepository ratingRepository,
        IServiceRequestRepository serviceRequestRepository)
    {
        _userRepository = userRepository;
        _skillProfileRepository = skillProfileRepository;
        _ratingRepository = ratingRepository;
        _serviceRequestRepository = serviceRequestRepository;
    }

    public async Task<ProviderProfileDto> GetProfileAsync(Guid providerId, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetProfileByIdAsync(providerId, cancellationToken);
        if (user is null)
        {
            throw new NotFoundAppException("We couldn't find that provider.");
        }

        var skills = await _skillProfileRepository.GetByUserIdAsync(providerId, cancellationToken);
        var reviews = await _ratingRepository.GetReceivedRatingsAsync(providerId, ReviewCount, cancellationToken);
        var (average, ratingCount) = await _ratingRepository.GetReceivedSummaryAsync(providerId, cancellationToken);
        var completedJobs = await _serviceRequestRepository.CountCompletedJobsForProvidersAsync(
            new[] { providerId }, cancellationToken);

        return new ProviderProfileDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Area = user.DefaultLocation?.AreaName,
            MemberSinceYear = user.CreatedAtUtc.Year,
            Rating = average.HasValue ? Math.Round(average.Value, 1) : null,
            RatingCount = ratingCount,
            CompletedJobs = completedJobs.TryGetValue(providerId, out var jobs) ? jobs : 0,
            Skills = skills
                .Select(s => new ProviderSkillDto
                {
                    Id = s.Id,
                    Description = s.Description,
                    Category = s.Category?.Name ?? string.Empty
                })
                .ToList(),
            Reviews = reviews
                .Select(r => new ProviderReviewDto
                {
                    Id = r.Id,
                    RaterName = r.Rater?.FullName ?? "A HunarLink user",
                    Score = r.Score,
                    Comment = r.Comment,
                    CreatedAtUtc = r.CreatedAtUtc
                })
                .ToList()
        };
    }
}
