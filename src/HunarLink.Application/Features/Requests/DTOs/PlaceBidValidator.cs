using FluentValidation;

namespace HunarLink.Application.Features.Requests.DTOs;

public class PlaceBidValidator : AbstractValidator<PlaceBidDto>
{
    public PlaceBidValidator()
    {
        RuleFor(x => x.CreditAmount)
            .GreaterThan(0m).WithMessage("Enter a bid greater than zero credits.")
            .LessThanOrEqualTo(100000m).WithMessage("That bid is unrealistically high.");

        // The message mirrors the Bid.Message column (nvarchar(500)); optional.
        RuleFor(x => x.VisitCharge)
            .GreaterThanOrEqualTo(0m).WithMessage("The visit charge can't be negative.")
            .LessThanOrEqualTo(HunarLink.Application.Common.CreditPolicy.MaxVisitCharge)
                .WithMessage($"Keep the visit charge at or under {HunarLink.Application.Common.CreditPolicy.MaxVisitCharge:0} credits.")
            .LessThanOrEqualTo(x => x.CreditAmount).WithMessage("The visit charge is part of your bid, so it can't be more than the bid.");

        RuleFor(x => x.Message)
            .MaximumLength(500).WithMessage("Keep your message under 500 characters.");
    }
}
