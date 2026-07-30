using FluentValidation;

namespace HunarLink.Application.Features.Auth.DTOs;

/// <summary>
/// Matches the Forgot Password screen: the single "Email or phone" field the
/// user types to request a 4-digit reset code (SRS FR-1, wireframe w-forgot).
/// </summary>
public class ForgotPasswordRequestDto
{
    public string EmailOrPhone { get; set; } = string.Empty;
}

public class ForgotPasswordRequestValidator : AbstractValidator<ForgotPasswordRequestDto>
{
    public ForgotPasswordRequestValidator()
    {
        RuleFor(x => x.EmailOrPhone)
            .NotEmpty().WithMessage("Enter your email or phone number.");
    }
}

/// <summary>
/// Returned right after a reset code is requested. Deliberately identical
/// whether or not the account exists — a password-reset form must never
/// reveal which emails/phones are registered (account-enumeration defence).
/// The frontend carries <see cref="EmailOrPhone"/> forward into the reset
/// step so the user doesn't retype it.
/// </summary>
public class ForgotPasswordResponseDto
{
    public string EmailOrPhone { get; set; } = string.Empty;

    /// <summary>Masked email/phone shown as reassurance ("code sent to a•••a@example.com").</summary>
    public string MaskedTarget { get; set; } = string.Empty;

    public DateTime OtpExpiresAtUtc { get; set; }

    /// <summary>Seconds the user must wait before "Resend code" is enabled again.</summary>
    public int ResendCooldownSeconds { get; set; }
}
