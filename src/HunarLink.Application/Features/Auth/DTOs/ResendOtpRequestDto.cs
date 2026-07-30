using FluentValidation;

namespace HunarLink.Application.Features.Auth.DTOs;

public class ResendOtpRequestDto
{
    public string EmailOrPhone { get; set; } = string.Empty;
}

public class ResendOtpRequestValidator : AbstractValidator<ResendOtpRequestDto>
{
    public ResendOtpRequestValidator()
    {
        RuleFor(x => x.EmailOrPhone)
            .NotEmpty().WithMessage("Missing account reference — please register again.");
    }
}

public class ResendOtpResponseDto
{
    public DateTime OtpExpiresAtUtc { get; set; }

    public int ResendCooldownSeconds { get; set; }
}
