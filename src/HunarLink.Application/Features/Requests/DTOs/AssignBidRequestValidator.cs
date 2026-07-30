using FluentValidation;

namespace HunarLink.Application.Features.Requests.DTOs;

public class AssignBidRequestValidator : AbstractValidator<AssignBidRequestDto>
{
    public AssignBidRequestValidator()
    {
        RuleFor(x => x.BidId)
            .NotEmpty().WithMessage("Choose a bid to assign.");
    }
}
