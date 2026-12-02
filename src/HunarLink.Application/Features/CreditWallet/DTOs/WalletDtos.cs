using FluentValidation;
using HunarLink.Application.Common;

namespace HunarLink.Application.Features.CreditWallet.DTOs;

/// <summary>Everything the Credit Wallet screen needs (wireframe w-wallet, FR-7/FR-8, UC-8/UC-9).</summary>
public class WalletSummaryDto
{
    /// <summary>Spendable credits right now.</summary>
    public decimal Balance { get; set; }

    /// <summary>Credits held in escrow for jobs this member requested that haven't been completed yet.</summary>
    public decimal EscrowHeld { get; set; }

    /// <summary>Net change in the balance since the start of this calendar month (UTC).</summary>
    public decimal MonthNet { get; set; }

    /// <summary>Credits received in the last 30 days (earnings, transfers in, bonuses).</summary>
    public decimal Earned30Days { get; set; }

    /// <summary>Credits spent in the last 30 days, net of refunds.</summary>
    public decimal Spent30Days { get; set; }

    /// <summary>Running balance over the last 30 days, oldest to newest. Empty when there's no history.</summary>
    public List<decimal> Trend { get; set; } = new();

    /// <summary>The largest amount a single transfer may move.</summary>
    public decimal MaxTransferAmount { get; set; } = CreditPolicy.MaxTransferAmount;
}

/// <summary>One line of the transaction history.</summary>
public class WalletTransactionDto
{
    public Guid Id { get; set; }

    /// <summary>"Earn" | "Spend" | "TransferIn" | "TransferOut" | "AdminAdjustment" | "Refund".</summary>
    public string Type { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    /// <summary>Signed effect on the balance: negative when credits left the wallet.</summary>
    public decimal Amount { get; set; }

    public DateTime TimestampUtc { get; set; }

    /// <summary>The job this movement belongs to, when there is one.</summary>
    public Guid? RequestId { get; set; }
}

public class WalletTransactionsPageDto
{
    public List<WalletTransactionDto> Items { get; set; } = new();

    /// <summary>All transactions the member has, so the client knows whether there is more to load.</summary>
    public int Total { get; set; }
}

public class TransferRequestDto
{
    /// <summary>The recipient's email or phone number, same as the login field.</summary>
    public string Recipient { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    /// <summary>Optional short note the recipient sees in their history.</summary>
    public string? Note { get; set; }
}

public class TransferResultDto
{
    public string RecipientName { get; set; } = string.Empty;
    public decimal Amount { get; set; }

    /// <summary>The sender's balance after the transfer.</summary>
    public decimal NewBalance { get; set; }
}

public class TransferRequestValidator : AbstractValidator<TransferRequestDto>
{
    public const int MaxNoteLength = 100;

    public TransferRequestValidator()
    {
        RuleFor(x => x.Recipient)
            .NotEmpty().WithMessage("Enter the recipient's email or phone number.")
            .MaximumLength(256);

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Enter an amount greater than zero.")
            .LessThanOrEqualTo(CreditPolicy.MaxTransferAmount)
            .WithMessage($"You can send at most {CreditPolicy.MaxTransferAmount:0.##} credits at a time.")
            .Must(amount => decimal.Round(amount, 2) == amount)
            .WithMessage("Credits can have at most 2 decimal places.");

        RuleFor(x => x.Note)
            .MaximumLength(MaxNoteLength).WithMessage($"Keep the note under {MaxNoteLength} characters.");
    }
}
