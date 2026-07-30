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
        RuleFor(x => x.Message)
            .MaximumLength(500).WithMessage("Keep your message under 500 characters.");
    }
}
