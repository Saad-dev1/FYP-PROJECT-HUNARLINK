using FluentValidation;

namespace HunarLink.Application.Features.Auth.DTOs;

public class VerifyOtpRequestValidator : AbstractValidator<VerifyOtpRequestDto>
{
    public VerifyOtpRequestValidator()
    {
        RuleFor(x => x.EmailOrPhone)
            .NotEmpty().WithMessage("Missing account reference — please register again.");

        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Enter the 4-digit code.")
            .Length(4).WithMessage("The code must be 4 digits.")
            .Matches(@"^\d{4}$").WithMessage("The code must contain only digits.");
    }
}
