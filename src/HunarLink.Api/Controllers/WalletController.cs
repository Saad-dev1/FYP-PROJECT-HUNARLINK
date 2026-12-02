using FluentValidation;
using HunarLink.Api.Extensions;
using HunarLink.Application.Features.CreditWallet.DTOs;
using HunarLink.Application.Features.CreditWallet.Services;
using HunarLink.Shared.Wrappers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HunarLink.Api.Controllers;

/// <summary>The member's credit wallet (SRS FR-7/FR-8, UC-8/UC-9, wireframe w-wallet).</summary>
[ApiController]
[Route("api/wallet")]
[Authorize]
public class WalletController : ControllerBase
{
    private readonly IWalletService _walletService;
    private readonly IValidator<TransferRequestDto> _transferValidator;

    public WalletController(IWalletService walletService, IValidator<TransferRequestDto> transferValidator)
    {
        _walletService = walletService;
        _transferValidator = transferValidator;
    }

    /// <summary>Balance, escrow held, monthly net, 30-day totals and trend.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<WalletSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken)
    {
        var result = await _walletService.GetSummaryAsync(User.GetUserId(), cancellationToken);
        return Ok(ApiResponse<WalletSummaryDto>.SuccessResponse(result));
    }

    /// <summary>A page of the transaction history, newest first.</summary>
    [HttpGet("transactions")]
    [ProducesResponseType(typeof(ApiResponse<WalletTransactionsPageDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTransactions([FromQuery] int skip = 0, [FromQuery] int take = 25, CancellationToken cancellationToken = default)
    {
        var result = await _walletService.GetTransactionsAsync(User.GetUserId(), skip, take, cancellationToken);
        return Ok(ApiResponse<WalletTransactionsPageDto>.SuccessResponse(result));
    }

    /// <summary>Sends credits to another member by email or phone.</summary>
    [HttpPost("transfer")]
    [ProducesResponseType(typeof(ApiResponse<TransferResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Transfer([FromBody] TransferRequestDto request, CancellationToken cancellationToken)
    {
        await _transferValidator.ValidateAndThrowAsync(request, cancellationToken);
        var result = await _walletService.TransferAsync(User.GetUserId(), request, cancellationToken);
        return Ok(ApiResponse<TransferResultDto>.SuccessResponse(result, $"Sent {result.Amount:0.##} credits to {result.RecipientName}."));
    }
}
