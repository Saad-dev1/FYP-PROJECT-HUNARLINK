using HunarLink.Application.Common.Interfaces;
using HunarLink.Application.Features.Profile.DTOs;
using HunarLink.Application.Features.ProviderProfile.DTOs;
using HunarLink.Domain.Entities;
using HunarLink.Shared.Exceptions;

namespace HunarLink.Application.Features.Profile.Services;

public class ProfileService : IProfileService
{
    /// <summary>Keeps the skill list a profile, not a dumping ground.</summary>
    public const int MaxSkills = 10;

    private readonly IUserRepository _userRepository;
    private readonly ISkillProfileRepository _skillProfileRepository;
    private readonly IReferenceDataRepository _referenceDataRepository;
    private readonly IRatingRepository _ratingRepository;
    private readonly IServiceRequestRepository _serviceRequestRepository;
    private readonly IWalletRepository _walletRepository;

    private const int ReviewCount = 10;

    public ProfileService(
        IUserRepository userRepository,
        ISkillProfileRepository skillProfileRepository,
        IReferenceDataRepository referenceDataRepository,
        IRatingRepository ratingRepository,
        IServiceRequestRepository serviceRequestRepository,
        IWalletRepository walletRepository)
    {
        _userRepository = userRepository;
        _skillProfileRepository = skillProfileRepository;
        _referenceDataRepository = referenceDataRepository;
        _ratingRepository = ratingRepository;
        _serviceRequestRepository = serviceRequestRepository;
        _walletRepository = walletRepository;
    }

    public Task<MyProfileDto> GetAsync(Guid userId, CancellationToken cancellationToken = default)
        => BuildAsync(userId, cancellationToken);

    public Task<decimal> GetBalanceAsync(Guid userId, CancellationToken cancellationToken = default)
        => _walletRepository.GetBalanceAsync(userId, cancellationToken);

    public async Task<MyProfileDto> UpdateAsync(Guid userId, UpdateProfileDto request, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken)
                   ?? throw new NotFoundAppException("We couldn't find your account.");

        if (request.DefaultLocationId.HasValue)
        {
            var locations = await _referenceDataRepository.GetLocationsAsync(cancellationToken);
            if (locations.All(l => l.Id != request.DefaultLocationId.Value))
            {
                throw new NotFoundAppException("That area isn't available. Pick one from the list.");
            }
        }

        user.FullName = request.FullName.Trim();
        user.Bio = string.IsNullOrWhiteSpace(request.Bio) ? null : request.Bio.Trim();
        user.DefaultLocationId = request.DefaultLocationId;
        await _userRepository.SaveChangesAsync(cancellationToken);

        return await BuildAsync(userId, cancellationToken);
    }

    public async Task<MyProfileDto> AddSkillAsync(Guid userId, SaveSkillDto request, CancellationToken cancellationToken = default)
    {
        await EnsureCategoryAsync(request.CategoryId, cancellationToken);

        var existing = await _skillProfileRepository.GetByUserIdAsync(userId, cancellationToken);
        if (existing.Count >= MaxSkills)
        {
            throw new ConflictAppException($"You can list up to {MaxSkills} skills. Remove one to add another.");
        }

        var description = request.Description.Trim();
        EnsureNotDuplicate(existing, request.CategoryId, description, exceptSkillId: null);

        await _skillProfileRepository.AddAsync(new SkillProfile
        {
            UserId = userId,
            CategoryId = request.CategoryId,
            Description = description
        }, cancellationToken);

        return await BuildAsync(userId, cancellationToken);
    }

    public async Task<MyProfileDto> UpdateSkillAsync(Guid userId, Guid skillId, SaveSkillDto request, CancellationToken cancellationToken = default)
    {
        var skill = await GetOwnSkillAsync(userId, skillId, cancellationToken);
        await EnsureCategoryAsync(request.CategoryId, cancellationToken);

        var description = request.Description.Trim();
        var existing = await _skillProfileRepository.GetByUserIdAsync(userId, cancellationToken);
        EnsureNotDuplicate(existing, request.CategoryId, description, exceptSkillId: skillId);

        skill.CategoryId = request.CategoryId;
        skill.Description = description;
        await _skillProfileRepository.SaveChangesAsync(cancellationToken);

        return await BuildAsync(userId, cancellationToken);
    }

    public async Task<MyProfileDto> RemoveSkillAsync(Guid userId, Guid skillId, CancellationToken cancellationToken = default)
    {
        var skill = await GetOwnSkillAsync(userId, skillId, cancellationToken);

        await _skillProfileRepository.RemoveAsync(skill, cancellationToken);

        return await BuildAsync(userId, cancellationToken);
    }

    // ---------- helpers ----------

    private async Task<SkillProfile> GetOwnSkillAsync(Guid userId, Guid skillId, CancellationToken cancellationToken)
    {
        var skill = await _skillProfileRepository.GetTrackedByIdAsync(skillId, cancellationToken);
        if (skill is null)
        {
            throw new NotFoundAppException("We couldn't find that skill.");
        }

        if (skill.UserId != userId)
        {
            throw new ForbiddenAppException("You can only change your own skills.");
        }

        return skill;
    }

    private async Task EnsureCategoryAsync(Guid categoryId, CancellationToken cancellationToken)
    {
        var categories = await _referenceDataRepository.GetActiveCategoriesAsync(cancellationToken);
        if (categories.All(c => c.Id != categoryId))
        {
            throw new NotFoundAppException("That category isn't available. Pick one from the list.");
        }
    }

    private static void EnsureNotDuplicate(IReadOnlyList<SkillProfile> existing, Guid categoryId, string description, Guid? exceptSkillId)
    {
        var duplicate = existing.Any(s =>
            s.Id != exceptSkillId &&
            s.CategoryId == categoryId &&
            string.Equals(s.Description, description, StringComparison.OrdinalIgnoreCase));

        if (duplicate)
        {
            throw new ConflictAppException("You've already listed that skill.");
        }
    }

    private async Task<MyProfileDto> BuildAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetProfileByIdAsync(userId, cancellationToken)
                   ?? throw new NotFoundAppException("We couldn't find your account.");

        var skills = await _skillProfileRepository.GetByUserIdAsync(userId, cancellationToken);
        var categories = await _referenceDataRepository.GetActiveCategoriesAsync(cancellationToken);
        var locations = await _referenceDataRepository.GetLocationsAsync(cancellationToken);
        var (average, ratingCount) = await _ratingRepository.GetReceivedSummaryAsync(userId, cancellationToken);
        var reviews = await _ratingRepository.GetReceivedRatingsAsync(userId, ReviewCount, cancellationToken);
        var completed = await _serviceRequestRepository.CountCompletedJobsForProvidersAsync(new[] { userId }, cancellationToken);
        var posted = await _serviceRequestRepository.CountPostedByRequesterAsync(userId, cancellationToken);

        return new MyProfileDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Phone = user.Phone,
            Bio = user.Bio,
            MemberSinceUtc = user.CreatedAtUtc,
            Rating = average.HasValue ? Math.Round(average.Value, 1) : null,
            RatingCount = ratingCount,
            CompletedJobs = completed.TryGetValue(userId, out var jobs) ? jobs : 0,
            PostedRequests = posted,
            Reviews = reviews
                .Select(r => new ProviderReviewDto
                {
                    Id = r.Id,
                    RaterName = r.Rater?.FullName ?? "A HunarLink user",
                    Score = r.Score,
                    Comment = r.Comment,
                    CreatedAtUtc = r.CreatedAtUtc
                })
                .ToList(),
            DefaultLocationId = user.DefaultLocationId,
            DefaultArea = user.DefaultLocation?.AreaName,
            IsProvider = skills.Count > 0,
            Skills = skills
                .Select(s => new MySkillDto
                {
                    Id = s.Id,
                    CategoryId = s.CategoryId,
                    Category = s.Category?.Name ?? string.Empty,
                    Description = s.Description
                })
                .ToList(),
            Categories = categories.Select(c => new ProfileOptionDto { Id = c.Id, Name = c.Name }).ToList(),
            Locations = locations.Select(l => new ProfileOptionDto { Id = l.Id, Name = l.AreaName }).ToList()
        };
    }
}
