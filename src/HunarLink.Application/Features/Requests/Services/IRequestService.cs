using HunarLink.Application.Features.Requests.DTOs;

namespace HunarLink.Application.Features.Requests.Services;

public interface IRequestService
{
    /// <summary>Predefined categories and areas for the Post Request form's dropdowns (SRS 10.2).</summary>
    Task<RequestFormOptionsDto> GetFormOptionsAsync(CancellationToken cancellationToken = default);

    /// <summary>Posts a new Open service request for the given requester (FR-3, UC-4).</summary>
    Task<CreatedRequestDto> CreateAsync(Guid requesterId, CreateRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Full detail of one request plus its bids, for the Request Detail &amp; Bids
    /// screen. Visible to the request's owner and to any provider who bid on it;
    /// anyone else is refused (SRS: bids are private to the parties involved).
    /// </summary>
    Task<RequestDetailDto> GetDetailAsync(Guid requestId, Guid currentUserId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Assigns a bid to a provider (FR-4/FR-7, UC-6): the request moves to
    /// Assigned, the chosen bid is Accepted and the rest Rejected, and the
    /// bid's credits are debited from the requester's wallet as one atomic,
    /// auditable transaction. Owner-only, and only while the request is Open.
    /// </summary>
    Task<RequestDetailDto> AssignBidAsync(Guid requestId, Guid bidId, Guid currentUserId, CancellationToken cancellationToken = default);

    /// <summary>
    /// The context a provider needs to place a bid (FR-4, UC-5, wireframe
    /// w-placebid): the request summary, the spread of competing bid amounts,
    /// and the caller's own standing — plus whether they're actually allowed to
    /// bid (request Open, not their own, not already bid on).
    /// </summary>
    Task<BidContextDto> GetBidContextAsync(Guid requestId, Guid currentUserId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Places a provider's bid on an open request (FR-4, UC-5). Enforces:
    /// the request exists and is Open, the caller isn't the requester, and they
    /// haven't already bid (one bid per provider). No credits move here — that
    /// only happens when the requester assigns the bid (FR-7).
    /// </summary>
    Task<PlacedBidDto> PlaceBidAsync(Guid requestId, Guid providerId, PlaceBidDto request, CancellationToken cancellationToken = default);
}
