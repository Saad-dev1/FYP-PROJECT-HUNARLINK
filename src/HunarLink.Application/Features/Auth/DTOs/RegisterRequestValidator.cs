using FluentValidation;
using HunarLink.Shared.Constants;

namespace HunarLink.Application.Features.Auth.DTOs;

public class RegisterRequestValidator : AbstractValidator<RegisterRequestDto>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Enter your full name.")
            .MaximumLength(150);

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Enter your email.")
            .EmailAddress().WithMessage("Enter a valid email address.")
            .MaximumLength(256);

        RuleFor(x => x.Phone)
            .NotEmpty().WithMessage("Enter your phone number.")
            .Matches(@"^03\d{9}$").WithMessage("Enter a valid phone number, e.g. 03xx-xxxxxxx.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Enter a password.")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters.");

        RuleFor(x => x.Role)
            .Must(role => role == RoleConstants.Requester || role == RoleConstants.Provider)
            .WithMessage("Choose whether you're mainly requesting or offering services.");
    }
}
