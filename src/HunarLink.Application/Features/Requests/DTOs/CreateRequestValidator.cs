using FluentValidation;

namespace HunarLink.Application.Features.Requests.DTOs;

public class CreateRequestValidator : AbstractValidator<CreateRequestDto>
{
    public CreateRequestValidator()
    {
        RuleFor(x => x.CategoryId)
            .NotEmpty().WithMessage("Choose a category.");

        RuleFor(x => x.LocationId)
            .NotEmpty().WithMessage("Choose an area.");

        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Give your request a short title.")
            // Matches ServiceRequestConfiguration's column length so validation
            // fails cleanly here instead of at the database.
            .MaximumLength(150).WithMessage("Keep the title under 150 characters.");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Describe what you need.")
            .MaximumLength(2000).WithMessage("Keep the description under 2000 characters.");

        RuleFor(x => x.CreditBudget)
            .GreaterThan(0).WithMessage("Set a credit budget greater than zero.");

        RuleFor(x => x.ServiceMode)
            .Must(m => m is "Physical" or "Digital").WithMessage("Choose whether this is a physical or a digital service.");
    }
}
