using HunarLink.Application.Common.Interfaces;
using HunarLink.Application.Features.Requests.DTOs;
using HunarLink.Domain.Entities;
using HunarLink.Domain.Enums;
using HunarLink.Shared.Exceptions;
using Microsoft.Extensions.Logging;

namespace HunarLink.Application.Features.Requests.Services;

public class RequestService : IRequestService
{
    private readonly IServiceRequestRepository _serviceRequestRepository;
    private readonly IReferenceDataRepository _referenceDataRepository;
    private readonly IRatingRepository _ratingRepository;
    private readonly IWalletRepository _walletRepository;
    private readonly IActivityLogRepository _activityLogRepository;
    private readonly ISkillProfileRepository _skillProfileRepository;
    private readonly ILogger<RequestService> _logger;

    public RequestService(
        IServiceRequestRepository serviceRequestRepository,
        IReferenceDataRepository referenceDataRepository,
        IRatingRepository ratingRepository,
        IWalletRepository walletRepository,
        IActivityLogRepository activityLogRepository,
        ISkillProfileRepository skillProfileRepository,
        ILogger<RequestService> logger)
    {
        _serviceRequestRepository = serviceRequestRepository;
        _referenceDataRepository = referenceDataRepository;
        _ratingRepository = ratingRepository;
        _walletRepository = walletRepository;
        _activityLogRepository = activityLogRepository;
        _skillProfileRepository = skillProfileRepository;
        _logger = logger;
    }

    public async Task<RequestFormOptionsDto> GetFormOptionsAsync(CancellationToken cancellationToken = default)
    {
        var categories = await _referenceDataRepository.GetActiveCategoriesAsync(cancellationToken);
        var locations = await _referenceDataRepository.GetLocationsAsync(cancellationToken);

        return new RequestFormOptionsDto
        {
            Categories = categories
                .Select(c => new CategoryOptionDto { Id = c.Id, Name = c.Name })
                .ToList(),
            Locations = locations
                .Select(l => new LocationOptionDto { Id = l.Id, AreaName = l.AreaName, City = l.City })
                .ToList()
        };
    }

    public async Task<CreatedRequestDto> CreateAsync(Guid requesterId, CreateRequestDto request, CancellationToken cancellationToken = default)
    {
        // Category and area must come from the predefined admin-managed lists
        // (SRS 10.2). Validate against them here so a bad id fails with a clear
        // message instead of a foreign-key error at the database.
        var categories = await _referenceDataRepository.GetActiveCategoriesAsync(cancellationToken);
        if (categories.All(c => c.Id != request.CategoryId))
        {
            throw new NotFoundAppException("That category isn't available. Pick one from the list.");
        }

        var locations = await _referenceDataRepository.GetLocationsAsync(cancellationToken);
        if (locations.All(l => l.Id != request.LocationId))
        {
            throw new NotFoundAppException("That area isn't available. Pick one from the list.");
        }

        var entity = new ServiceRequest
        {
            RequesterId = requesterId,
            CategoryId = request.CategoryId,
            LocationId = request.LocationId,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            CreditBudget = request.CreditBudget,
            Status = ServiceRequestStatus.Open,
            ServiceMode = request.ServiceMode == "Digital" ? ServiceMode.Digital : ServiceMode.Physical
        };

        // Staged on the same context, then committed together by AddAsync's save.
        _activityLogRepository.Add(new ActivityLog
        {
            UserId = requesterId,
            Action = "Request posted",
            Details = $"You posted \"{entity.Title}\" with a budget of {entity.CreditBudget:0.##} credits.",
            TimestampUtc = DateTime.UtcNow
        });

        await _serviceRequestRepository.AddAsync(entity, cancellationToken);

        _logger.LogInformation("Requester {RequesterId} posted request {RequestId} (\"{Title}\").",
            requesterId, entity.Id, entity.Title);

        return new CreatedRequestDto
        {
            Id = entity.Id,
            Title = entity.Title,
            Status = entity.Status.ToString()
        };
    }

    public async Task<RequestDetailDto> GetDetailAsync(Guid requestId, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        var request = await _serviceRequestRepository.GetDetailAsync(requestId, cancellationToken);
        if (request is null)
        {
            throw new NotFoundAppException("We couldn't find that request.");
        }

        var isOwner = request.RequesterId == currentUserId;
        var hasBid = request.Bids.Any(b => b.ProviderId == currentUserId);
        if (!isOwner && !hasBid)
        {
            // Bids are private to the requester and the providers who placed
            // them — nobody else gets to see the field of competing offers.
            throw new ForbiddenAppException("You don't have access to this request's bids.");
        }

        return await MapDetailAsync(request, isOwner, cancellationToken);
    }

    public async Task<RequestDetailDto> AssignBidAsync(Guid requestId, Guid bidId, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        var request = await _serviceRequestRepository.GetForAssignmentAsync(requestId, cancellationToken);
        if (request is null)
        {
            throw new NotFoundAppException("We couldn't find that request.");
        }

        if (request.RequesterId != currentUserId)
        {
            throw new ForbiddenAppException("Only the person who posted this request can assign a bid.");
        }

        if (request.Status != ServiceRequestStatus.Open)
        {
            throw new ConflictAppException("This request is no longer open — a bid has already been assigned or it was closed.");
        }

        var winningBid = request.Bids.FirstOrDefault(b => b.Id == bidId);
        if (winningBid is null)
        {
            throw new NotFoundAppException("That bid is no longer available on this request.");
        }

        if (winningBid.Status != BidStatus.Submitted)
        {
            throw new ConflictAppException("That bid can't be assigned — it's already been actioned or withdrawn.");
        }

        var wallet = await _walletRepository.GetTrackedByUserIdAsync(currentUserId, cancellationToken);
        if (wallet is null)
        {
            throw new NotFoundAppException("We couldn't find your credit wallet.");
        }

        // Credits are only spent at the moment of assignment (FR-7; the Post
        // Request escrow banner). Guard the balance before mutating anything.
        if (wallet.Balance < winningBid.CreditAmount)
        {
            throw new AppException(
                $"You don't have enough credits to assign this bid. It needs {winningBid.CreditAmount:0.##}, but your balance is {wallet.Balance:0.##}.");
        }

        var providerName = winningBid.Provider?.FullName ?? "the provider";
        var now = DateTime.UtcNow;

        // ---- State transitions (UC-6: assigning closes the request to further bids) ----
        request.Status = ServiceRequestStatus.Assigned;
        request.AssignedBidId = winningBid.Id;
        request.AssignedAtUtc = now;
        // Physical jobs: a 4-digit code the requester shows the provider on arrival (proves the visit).
        request.ArrivalCode = request.ServiceMode == ServiceMode.Physical
            ? System.Security.Cryptography.RandomNumberGenerator.GetInt32(1000, 10000).ToString()
            : null;
        winningBid.Status = BidStatus.Accepted;
        foreach (var other in request.Bids.Where(b => b.Id != winningBid.Id && b.Status == BidStatus.Submitted))
        {
            other.Status = BidStatus.Rejected;
        }

        // ---- Credit movement (NFR-3: atomic + auditable) ----
        wallet.Balance -= winningBid.CreditAmount;
        _walletRepository.AddTransaction(new CreditTransaction
        {
            WalletId = wallet.Id,
            Type = CreditTransactionType.Spend,
            Amount = winningBid.CreditAmount,
            RelatedServiceRequestId = request.Id,
            Description = $"Held for \"{request.Title}\" — assigned to {providerName}",
            TimestampUtc = now
        });

        _activityLogRepository.Add(new ActivityLog
        {
            UserId = currentUserId,
            Action = "Bid assigned",
            Details = $"You assigned {providerName}'s bid of {winningBid.CreditAmount:0.##} credits on \"{request.Title}\".",
            TimestampUtc = now
        });
        _activityLogRepository.Add(new ActivityLog
        {
            UserId = winningBid.ProviderId,
            Action = "Bid accepted",
            Details = $"Your bid of {winningBid.CreditAmount:0.##} credits on \"{request.Title}\" was accepted.",
            TimestampUtc = now
        });

        // Single SaveChanges over the shared context → the whole assignment
        // (request, bids, wallet, transaction, activity) commits atomically.
        await _serviceRequestRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Request {RequestId} assigned to provider {ProviderId} (bid {BidId}, {Amount} credits).",
            request.Id, winningBid.ProviderId, winningBid.Id, winningBid.CreditAmount);

        // Re-read as the shared detail model so the client gets the same shape
        // it renders elsewhere, now reflecting the assignment.
        var updated = await _serviceRequestRepository.GetDetailAsync(requestId, cancellationToken);
        return await MapDetailAsync(updated!, isOwner: true, cancellationToken);
    }

    public async Task<BidContextDto> GetBidContextAsync(Guid requestId, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        var request = await _serviceRequestRepository.GetDetailAsync(requestId, cancellationToken);
        if (request is null)
        {
            throw new NotFoundAppException("We couldn't find that request.");
        }

        var isOwner = request.RequesterId == currentUserId;
        var alreadyBid = request.Bids.Any(b => b.ProviderId == currentUserId);
        var isOpen = request.Status == ServiceRequestStatus.Open;
        var hasSkillProfile = await _skillProfileRepository.HasAnyAsync(currentUserId, cancellationToken);

        // Only the still-open competing offers, amounts ascending — the "Current
        // bids: 42 · 48 · 50" hint. Identities stay private to the requester.
        var currentBids = request.Bids
            .Where(b => b.Status == BidStatus.Submitted)
            .OrderBy(b => b.CreditAmount)
            .Select(b => b.CreditAmount)
            .ToList();

        var (ratingAverage, ratingCount) = await _ratingRepository.GetReceivedSummaryAsync(currentUserId, cancellationToken);
        var completedJobs = await _serviceRequestRepository.CountCompletedJobsForProvidersAsync(
            new[] { currentUserId }, cancellationToken);
        var balance = await _walletRepository.GetBalanceAsync(currentUserId, cancellationToken);

        return new BidContextDto
        {
            RequestId = request.Id,
            Title = request.Title,
            Category = request.Category?.Name ?? string.Empty,
            Area = request.Location?.AreaName ?? string.Empty,
            CreditBudget = request.CreditBudget,
            ServiceMode = request.ServiceMode.ToString(),
            Status = request.Status.ToString(),
            IsOwner = isOwner,
            AlreadyBid = alreadyBid,
            HasSkillProfile = hasSkillProfile,
            CanBid = isOpen && !isOwner && !alreadyBid && hasSkillProfile,
            CurrentBids = currentBids,
            Standing = new ProviderStandingDto
            {
                Rating = ratingAverage.HasValue ? Math.Round(ratingAverage.Value, 1) : null,
                RatingCount = ratingCount,
                CompletedJobs = completedJobs.TryGetValue(currentUserId, out var jobs) ? jobs : 0,
                Balance = balance
            }
        };
    }

    public async Task<PlacedBidDto> PlaceBidAsync(Guid requestId, Guid providerId, PlaceBidDto request, CancellationToken cancellationToken = default)
    {
        var serviceRequest = await _serviceRequestRepository.GetDetailAsync(requestId, cancellationToken);
        if (serviceRequest is null)
        {
            throw new NotFoundAppException("We couldn't find that request.");
        }

        if (serviceRequest.RequesterId == providerId)
        {
            throw new ForbiddenAppException("You can't bid on your own request.");
        }

        if (serviceRequest.Status != ServiceRequestStatus.Open)
        {
            throw new ConflictAppException("This request is no longer open for bids.");
        }

        // Offering a service means having a skill profile (FR-2): a member
        // with no listed skills can request but not bid.
        if (!await _skillProfileRepository.HasAnyAsync(providerId, cancellationToken))
        {
            throw new AppException("Add at least one skill to your profile before bidding on requests.");
        }

        // One bid per provider, per request (SRS UC-5; also a unique index on
        // Bids). Check first so the provider gets a clear message instead of a
        // database constraint error.
        if (await _serviceRequestRepository.ProviderHasBidAsync(requestId, providerId, cancellationToken))
        {
            throw new ConflictAppException("You've already placed a bid on this request.");
        }

        var trimmedMessage = string.IsNullOrWhiteSpace(request.Message) ? null : request.Message.Trim();
        var now = DateTime.UtcNow;

        var bid = new Bid
        {
            ServiceRequestId = requestId,
            ProviderId = providerId,
            CreditAmount = request.CreditAmount,
            Message = trimmedMessage,
            VisitCharge = serviceRequest.ServiceMode == ServiceMode.Physical ? request.VisitCharge : 0m,
            Status = BidStatus.Submitted
        };

        // Staged on the same context, then committed together by AddBidAsync's
        // save — the bid and both activity entries land atomically.
        _activityLogRepository.Add(new ActivityLog
        {
            UserId = providerId,
            Action = "Bid placed",
            Details = $"You bid {request.CreditAmount:0.##} credits on \"{serviceRequest.Title}\".",
            TimestampUtc = now
        });
        _activityLogRepository.Add(new ActivityLog
        {
            UserId = serviceRequest.RequesterId,
            Action = "New bid received",
            Details = $"A provider bid {request.CreditAmount:0.##} credits on \"{serviceRequest.Title}\".",
            TimestampUtc = now
        });

        await _serviceRequestRepository.AddBidAsync(bid, cancellationToken);

        _logger.LogInformation(
            "Provider {ProviderId} placed bid {BidId} ({Amount} credits) on request {RequestId}.",
            providerId, bid.Id, bid.CreditAmount, requestId);

        return new PlacedBidDto
        {
            Id = bid.Id,
            CreditAmount = bid.CreditAmount,
            Status = bid.Status.ToString()
        };
    }

    private async Task<RequestDetailDto> MapDetailAsync(ServiceRequest request, bool isOwner, CancellationToken cancellationToken)
    {
        var providerIds = request.Bids.Select(b => b.ProviderId).Distinct().ToList();
        var ratings = await _ratingRepository.GetReceivedSummariesAsync(providerIds, cancellationToken);
        var completedJobs = await _serviceRequestRepository.CountCompletedJobsForProvidersAsync(providerIds, cancellationToken);

        var bestValueId = BestValueBidId(request);

        var bids = request.Bids
            // Accepted bid (if any) first, then the rest ordered by the lowest
            // ask — cheapest offers are what the requester scans first.
            .OrderByDescending(b => b.Status == BidStatus.Accepted)
            .ThenBy(b => b.CreditAmount)
            .Select(b =>
            {
                var hasRating = ratings.TryGetValue(b.ProviderId, out var summary);
                return new BidSummaryDto
                {
                    Id = b.Id,
                    ProviderId = b.ProviderId,
                    ProviderName = b.Provider?.FullName ?? "Provider",
                    CreditAmount = b.CreditAmount,
                    Message = b.Message,
                    VisitCharge = b.VisitCharge,
                    Status = b.Status.ToString(),
                    ProviderRating = hasRating ? Math.Round(summary.Average, 1) : null,
                    ProviderRatingCount = hasRating ? summary.Count : 0,
                    ProviderCompletedJobs = completedJobs.TryGetValue(b.ProviderId, out var jobs) ? jobs : 0,
                    IsBestValue = b.Id == bestValueId,
                    CreatedAtUtc = b.CreatedAtUtc
                };
            })
            .ToList();

        return new RequestDetailDto
        {
            Id = request.Id,
            Title = request.Title,
            Description = request.Description,
            Category = request.Category?.Name ?? string.Empty,
            Area = request.Location?.AreaName ?? string.Empty,
            CreditBudget = request.CreditBudget,
            RequesterName = request.Requester?.FullName ?? string.Empty,
            ServiceMode = request.ServiceMode.ToString(),
            Status = request.Status.ToString(),
            AssignedBidId = request.AssignedBidId,
            CreatedAtUtc = request.CreatedAtUtc,
            CanAssign = isOwner && request.Status == ServiceRequestStatus.Open,
            IsOwner = isOwner,
            CanCancel = isOwner && request.Status == ServiceRequestStatus.Open,
            Bids = bids
        };
    }

    /// <summary>
    /// The "Best value" bid (wireframe w-bids): only meaningful while the
    /// request is Open and still receiving offers. The lowest credit ask wins;
    /// ties break to the earlier bid. Null when the request is already assigned
    /// or has no open bids.
    /// </summary>
    private static Guid? BestValueBidId(ServiceRequest request)
    {
        if (request.Status != ServiceRequestStatus.Open)
        {
            return null;
        }

        return request.Bids
            .Where(b => b.Status == BidStatus.Submitted)
            .OrderBy(b => b.CreditAmount)
            .ThenBy(b => b.CreatedAtUtc)
            .Select(b => (Guid?)b.Id)
            .FirstOrDefault();
    }
}
