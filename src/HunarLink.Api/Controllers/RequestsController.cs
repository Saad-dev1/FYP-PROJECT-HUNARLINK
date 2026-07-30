using FluentValidation;
using HunarLink.Api.Extensions;
using HunarLink.Application.Features.Requests.DTOs;
using HunarLink.Application.Features.Requests.Services;
using HunarLink.Shared.Wrappers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HunarLink.Api.Controllers;

[ApiController]
[Route("api/requests")]
[Authorize]
public class RequestsController : ControllerBase
{
    private readonly IRequestService _requestService;
    private readonly IValidator<CreateRequestDto> _createValidator;
    private readonly IValidator<AssignBidRequestDto> _assignValidator;
    private readonly IValidator<PlaceBidDto> _placeBidValidator;

    public RequestsController(
        IRequestService requestService,
        IValidator<CreateRequestDto> createValidator,
        IValidator<AssignBidRequestDto> assignValidator,
        IValidator<PlaceBidDto> placeBidValidator)
    {
        _requestService = requestService;
        _createValidator = createValidator;
        _assignValidator = assignValidator;
        _placeBidValidator = placeBidValidator;
    }

    /// <summary>Category + area options for the Post Request form's dropdowns (SRS 10.2, wireframe w-post).</summary>
    [HttpGet("form-options")]
    [ProducesResponseType(typeof(ApiResponse<RequestFormOptionsDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetFormOptions(CancellationToken cancellationToken)
    {
        var result = await _requestService.GetFormOptionsAsync(cancellationToken);

        return Ok(ApiResponse<RequestFormOptionsDto>.SuccessResponse(result));
    }

    /// <summary>Posts a new service request (SRS FR-3, UC-4, wireframe w-post).</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<CreatedRequestDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Create([FromBody] CreateRequestDto request, CancellationToken cancellationToken)
    {
        await _createValidator.ValidateAndThrowAsync(request, cancellationToken);

        var result = await _requestService.CreateAsync(User.GetUserId(), request, cancellationToken);

        return Ok(ApiResponse<CreatedRequestDto>.SuccessResponse(result, "Request published. Providers can start bidding now."));
    }

    /// <summary>Full detail of a request with its bids (SRS FR-4, UC-6, wireframe w-bids). Visible to the owner and to providers who bid.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<RequestDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDetail(Guid id, CancellationToken cancellationToken)
    {
        var result = await _requestService.GetDetailAsync(id, User.GetUserId(), cancellationToken);

        return Ok(ApiResponse<RequestDetailDto>.SuccessResponse(result));
    }

    /// <summary>Assigns one bid to a provider, closing the request to further bids (SRS FR-4/FR-7, UC-6).</summary>
    [HttpPost("{id:guid}/assign")]
    [ProducesResponseType(typeof(ApiResponse<RequestDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Assign(Guid id, [FromBody] AssignBidRequestDto request, CancellationToken cancellationToken)
    {
        await _assignValidator.ValidateAndThrowAsync(request, cancellationToken);

        var result = await _requestService.AssignBidAsync(id, request.BidId, User.GetUserId(), cancellationToken);

        return Ok(ApiResponse<RequestDetailDto>.SuccessResponse(result, "Bid assigned. The request is now in progress with your chosen provider."));
    }

    /// <summary>Context for the Place Bid screen — request summary, competing bids, and the caller's standing (SRS FR-4, UC-5, wireframe w-placebid).</summary>
    [HttpGet("{id:guid}/bid-context")]
    [ProducesResponseType(typeof(ApiResponse<BidContextDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBidContext(Guid id, CancellationToken cancellationToken)
    {
        var result = await _requestService.GetBidContextAsync(id, User.GetUserId(), cancellationToken);

        return Ok(ApiResponse<BidContextDto>.SuccessResponse(result));
    }

    /// <summary>Places a provider's bid on an open request (SRS FR-4, UC-5, wireframe w-placebid). One bid per provider, per request.</summary>
    [HttpPost("{id:guid}/bids")]
    [ProducesResponseType(typeof(ApiResponse<PlacedBidDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> PlaceBid(Guid id, [FromBody] PlaceBidDto request, CancellationToken cancellationToken)
    {
        await _placeBidValidator.ValidateAndThrowAsync(request, cancellationToken);

        var result = await _requestService.PlaceBidAsync(id, User.GetUserId(), request, cancellationToken);

        return Ok(ApiResponse<PlacedBidDto>.SuccessResponse(result, "Bid submitted. You'll be notified if the requester assigns it to you."));
    }
}
