using HunarLink.Application.Common;
using HunarLink.Application.Common.Interfaces;
using HunarLink.Application.Features.CreditWallet.DTOs;
using HunarLink.Domain.Entities;
using HunarLink.Domain.Enums;
using HunarLink.Shared.Exceptions;
using Microsoft.Extensions.Logging;

namespace HunarLink.Application.Features.CreditWallet.Services;

public class WalletService : IWalletService
{
    private const int MaxPageSize = 100;
    private const int TrendDays = 30;

    private readonly IWalletRepository _walletRepository;
    private readonly IUserRepository _userRepository;
    private readonly IServiceRequestRepository _serviceRequestRepository;
    private readonly IActivityLogRepository _activityLogRepository;
    private readonly ILogger<WalletService> _logger;

    public WalletService(
        IWalletRepository walletRepository,
        IUserRepository userRepository,
        IServiceRequestRepository serviceRequestRepository,
        IActivityLogRepository activityLogRepository,
        ILogger<WalletService> logger)
    {
        _walletRepository = walletRepository;
        _userRepository = userRepository;
        _serviceRequestRepository = serviceRequestRepository;
        _activityLogRepository = activityLogRepository;
        _logger = logger;
    }

    public async Task<WalletSummaryDto> GetSummaryAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var balance = await _walletRepository.GetBalanceAsync(userId, cancellationToken);
        var escrow = await _serviceRequestRepository.SumEscrowHeldAsync(userId, cancellationToken);

        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var windowStart = now.AddDays(-TrendDays);
        var transactions = await _walletRepository.GetTransactionsSinceAsync(
            userId, windowStart < monthStart ? windowStart : monthStart, cancellationToken);

        var last30 = transactions.Where(t => t.TimestampUtc >= windowStart).ToList();

        // "Earned" = credits that arrived (earnings, transfers in, bonuses). A
        // refund is your own money coming back, so it reduces "spent" instead.
        var earned = last30
            .Where(t => t.Type is CreditTransactionType.Earn or CreditTransactionType.TransferIn or CreditTransactionType.AdminAdjustment)
            .Sum(t => t.Amount);
        var spent = last30.Where(t => t.Type is CreditTransactionType.Spend or CreditTransactionType.TransferOut).Sum(t => t.Amount)
                    - last30.Where(t => t.Type == CreditTransactionType.Refund).Sum(t => t.Amount);

        return new WalletSummaryDto
        {
            Balance = balance,
            EscrowHeld = escrow,
            MonthNet = transactions.Where(t => t.TimestampUtc >= monthStart).Sum(CreditMath.Signed),
            Earned30Days = earned,
            Spent30Days = Math.Max(0m, spent),
            Trend = CreditMath.BuildTrend(last30, balance)
        };
    }

    public async Task<WalletTransactionsPageDto> GetTransactionsAsync(Guid userId, int skip, int take, CancellationToken cancellationToken = default)
    {
        skip = Math.Max(0, skip);
        take = Math.Clamp(take, 1, MaxPageSize);

        var items = await _walletRepository.GetTransactionsPageAsync(userId, skip, take, cancellationToken);
        var total = await _walletRepository.CountTransactionsAsync(userId, cancellationToken);

        return new WalletTransactionsPageDto
        {
            Total = total,
            Items = items.Select(t => new WalletTransactionDto
            {
                Id = t.Id,
                Type = t.Type.ToString(),
                Description = t.Description ?? DefaultDescription(t.Type),
                Amount = CreditMath.Signed(t),
                TimestampUtc = t.TimestampUtc,
                RequestId = t.RelatedServiceRequestId
            }).ToList()
        };
    }

    public async Task<TransferResultDto> TransferAsync(Guid senderId, TransferRequestDto request, CancellationToken cancellationToken = default)
    {
        var amount = decimal.Round(request.Amount, 2);
        if (amount <= 0)
        {
            throw new AppException("Enter an amount greater than zero.");
        }

        if (amount > CreditPolicy.MaxTransferAmount)
        {
            throw new AppException($"You can send at most {CreditPolicy.MaxTransferAmount:0.##} credits at a time.");
        }

        var sender = await _userRepository.GetByIdAsync(senderId, cancellationToken)
                     ?? throw new NotFoundAppException("We couldn't find your account.");

        var recipient = await _userRepository.GetByEmailOrPhoneAsync(request.Recipient.Trim(), cancellationToken);

        // Same answer for "no such member", an inactive/unverified account and
        // an admin account, so a transfer form can't be used to probe who exists.
        if (recipient is null || !recipient.IsActive || !recipient.IsEmailVerified || recipient.Role != UserRole.Member)
        {
            throw new NotFoundAppException("We couldn't find an active member with that email or phone number.");
        }

        if (recipient.Id == sender.Id)
        {
            throw new AppException("You can't send credits to yourself.");
        }

        var senderWallet = await _walletRepository.GetTrackedByUserIdAsync(sender.Id, cancellationToken)
                           ?? throw new NotFoundAppException("We couldn't find your credit wallet.");
        var recipientWallet = await _walletRepository.GetTrackedByUserIdAsync(recipient.Id, cancellationToken)
                              ?? throw new NotFoundAppException("We couldn't find the recipient's credit wallet.");

        if (senderWallet.Balance < amount)
        {
            throw new AppException(
                $"You don't have enough credits. You're sending {amount:0.##}, but your balance is {senderWallet.Balance:0.##}.");
        }

        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        var now = DateTime.UtcNow;

        senderWallet.Balance -= amount;
        recipientWallet.Balance += amount;

        _walletRepository.AddTransaction(new CreditTransaction
        {
            WalletId = senderWallet.Id,
            Type = CreditTransactionType.TransferOut,
            Amount = amount,
            Description = $"Transfer to {recipient.FullName}" + (note is null ? string.Empty : $" · {note}"),
            TimestampUtc = now
        });
        _walletRepository.AddTransaction(new CreditTransaction
        {
            WalletId = recipientWallet.Id,
            Type = CreditTransactionType.TransferIn,
            Amount = amount,
            Description = $"Transfer from {sender.FullName}" + (note is null ? string.Empty : $" · {note}"),
            TimestampUtc = now
        });

        _activityLogRepository.Add(new ActivityLog
        {
            UserId = sender.Id,
            Action = "Credits sent",
            Details = $"You sent {amount:0.##} credits to {recipient.FullName}.",
            TimestampUtc = now
        });
        _activityLogRepository.Add(new ActivityLog
        {
            UserId = recipient.Id,
            Action = "Credits received",
            Details = $"{sender.FullName} sent you {amount:0.##} credits.",
            TimestampUtc = now
        });

        // One save: both wallets, both ledger entries and both notifications
        // commit together or not at all. The concurrency token on
        // Wallet.Balance makes two racing transfers fail rather than overdraw.
        await _walletRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Transfer of {Amount} credits from {SenderId} to {RecipientId}.", amount, sender.Id, recipient.Id);

        return new TransferResultDto
        {
            RecipientName = recipient.FullName,
            Amount = amount,
            NewBalance = senderWallet.Balance
        };
    }

    private static string DefaultDescription(CreditTransactionType type) => type switch
    {
        CreditTransactionType.Earn => "Credits earned",
        CreditTransactionType.Spend => "Credits spent",
        CreditTransactionType.TransferIn => "Transfer received",
        CreditTransactionType.TransferOut => "Transfer sent",
        CreditTransactionType.Refund => "Refund",
        _ => "Credit adjustment"
    };
}
