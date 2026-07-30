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
}
