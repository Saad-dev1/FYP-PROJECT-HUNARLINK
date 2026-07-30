namespace HunarLink.Application.Features.Auth.DTOs;

/// <summary>Matches the OTP Verify screen: the 4-digit code entered against whichever identifier registration used (SRS UC-1).</summary>
public class VerifyOtpRequestDto
{
    public string EmailOrPhone { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;
}
