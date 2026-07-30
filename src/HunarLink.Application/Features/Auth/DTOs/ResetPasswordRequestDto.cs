using FluentValidation;

namespace HunarLink.Application.Features.Auth.DTOs;

/// <summary>
/// Matches the Reset Password step: the 4-digit code the user received plus
/// their chosen new password, keyed to whichever identifier they entered on
/// the Forgot Password screen (SRS FR-1).
/// </summary>
public class ResetPasswordRequestDto
{
    public string EmailOrPhone { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;

    public string NewPassword { get; set; } = string.Empty;
}

public class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequestDto>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(x => x.EmailOrPhone)
            .NotEmpty().WithMessage("Missing account reference — start again from Forgot Password.");

        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Enter the 4-digit code.")
            .Matches(@"^\d{4}$").WithMessage("The code must be 4 digits.");

        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage("Enter a new password.")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters.");
    }
}
