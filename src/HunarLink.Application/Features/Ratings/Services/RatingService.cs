using HunarLink.Application.Common.Interfaces;
using HunarLink.Application.Features.Ratings.DTOs;
using HunarLink.Domain.Entities;
using HunarLink.Domain.Enums;
using HunarLink.Shared.Exceptions;
using Microsoft.Extensions.Logging;

namespace HunarLink.Application.Features.Ratings.Services;

public class RatingService : IRatingService
{
    private readonly IServiceRequestRepository _serviceRequestRepository;
    private readonly IRatingRepository _ratingRepository;
    private readonly IActivityLogRepository _activityLogRepository;
    private readonly ILogger<RatingService> _logger;

    public RatingService(
        IServiceRequestRepository serviceRequestRepository,
        IRatingRepository ratingRepository,
        IActivityLogRepository activityLogRepository,
        ILogger<RatingService> logger)
    {
        _serviceRequestRepository = serviceRequestRepository;
        _ratingRepository = ratingRepository;
        _activityLogRepository = activityLogRepository;
        _logger = logger;
    }

    public async Task<RatingContextDto> GetContextAsync(Guid requestId, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        var (request, ratee, rateeRole) = await LoadAsync(requestId, currentUserId, cancellationToken);
        var existing = await _ratingRepository.GetByRaterAsync(requestId, currentUserId, cancellationToken);

        return Map(request, ratee, rateeRole, existing);
    }

    public async Task<RatingContextDto> SubmitAsync(Guid requestId, Guid currentUserId, SubmitRatingDto dto, CancellationToken cancellationToken = default)
    {
        var (request, ratee, rateeRole) = await LoadAsync(requestId, currentUserId, cancellationToken);

        // Feedback is for finished work only (UC-10).
        if (request.Status != ServiceRequestStatus.Completed)
        {
            throw new ConflictAppException("You can rate a job once it's completed.");
        }

        // One rating per party per job (UC-10; also a unique index).
        if (await _ratingRepository.GetByRaterAsync(requestId, currentUserId, cancellationToken) is not null)
        {
            throw new ConflictAppException("You've already rated this job.");
        }

        var comment = string.IsNullOrWhiteSpace(dto.Comment) ? null : dto.Comment.Trim();
        var now = DateTime.UtcNow;

        var rating = new Rating
        {
            ServiceRequestId = requestId,
            RaterId = currentUserId,
            RateeId = ratee.Id,
            Score = dto.Score,
            Comment = comment
        };

        // Staged on the shared context and committed by AddAsync's save, so the
        // rating and the notification land together.
        _activityLogRepository.Add(new ActivityLog
        {
            UserId = ratee.Id,
            Action = "New review",
            Details = $"You received {dto.Score} {(dto.Score == 1 ? "star" : "stars")} for \"{request.Title}\"." + (comment is null ? "" : $" \"{comment}\""),
            TimestampUtc = now
        });
        _activityLogRepository.Add(new ActivityLog
        {
            UserId = currentUserId,
            Action = "Review submitted",
            Details = $"You rated {ratee.FullName} {dto.Score} {(dto.Score == 1 ? "star" : "stars")} for \"{request.Title}\".",
            TimestampUtc = now
        });

        await _ratingRepository.AddAsync(rating, cancellationToken);

        _logger.LogInformation("User {RaterId} rated {RateeId} {Score} stars on request {RequestId}.", currentUserId, ratee.Id, dto.Score, requestId);

        return Map(request, ratee, rateeRole, rating);
    }

    // ---------- helpers ----------

    /// <summary>Loads the job and works out who the caller would be rating. Only the two parties on the job can rate.</summary>
    private async Task<(ServiceRequest Request, User Ratee, string RateeRole)> LoadAsync(Guid requestId, Guid userId, CancellationToken cancellationToken)
    {
        var request = await _serviceRequestRepository.GetForTrackingAsync(requestId, cancellationToken);
        if (request is null)
        {
            throw new NotFoundAppException("We couldn't find that job.");
        }

        var assignedBid = request.AssignedBidId.HasValue
            ? request.Bids.FirstOrDefault(b => b.Id == request.AssignedBidId.Value)
            : null;

        if (assignedBid is null)
        {
            throw new ConflictAppException("This request was never assigned, so there's nothing to rate.");
        }

        if (request.RequesterId == userId)
        {
            var provider = assignedBid.Provider ?? new User { Id = assignedBid.ProviderId, FullName = "the provider" };
            return (request, provider, JobRoles.Provider);
        }

        if (assignedBid.ProviderId == userId)
        {
            var requester = request.Requester ?? new User { Id = request.RequesterId, FullName = "the requester" };
            return (request, requester, JobRoles.Requester);
        }

        throw new ForbiddenAppException("Only the requester and the assigned provider can rate this job.");
    }

    private static RatingContextDto Map(ServiceRequest request, User ratee, string rateeRole, Rating? existing) => new()
    {
        RequestId = request.Id,
        Title = request.Title,
        Counterparty = ratee.FullName,
        CounterpartyRole = rateeRole,
        AlreadyRated = existing is not null,
        CanRate = existing is null && request.Status == ServiceRequestStatus.Completed,
        ExistingScore = existing?.Score,
        ExistingComment = existing?.Comment
    };

    private static class JobRoles
    {
        public const string Requester = "Requester";
        public const string Provider = "Provider";
    }
}
