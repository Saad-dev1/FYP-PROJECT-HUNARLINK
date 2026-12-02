using FluentValidation;

namespace HunarLink.Application.Features.Cancellation.DTOs;

/// <summary>Body of a cancel call. The reason is optional but kept on the request for the other party and the admin.</summary>
public class CancelRequestDto
{
    public string? Reason { get; set; }
}

public class CancelRequestValidator : AbstractValidator<CancelRequestDto>
{
    /// <summary>Matches the column length on ServiceRequest.CancellationReason.</summary>
    public const int MaxReasonLength = 300;

    public CancelRequestValidator()
    {
        RuleFor(x => x.Reason)
            .MaximumLength(MaxReasonLength).WithMessage($"Keep the reason under {MaxReasonLength} characters.");
    }
}

/// <summary>What the caller needs to show after cancelling.</summary>
public class CancelResultDto
{
    public Guid RequestId { get; set; }

    /// <summary>Always "Cancelled".</summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>Credits returned to the requester's wallet. Zero when nothing had been escrowed yet (an Open request).</summary>
    public decimal RefundedCredits { get; set; }
}
