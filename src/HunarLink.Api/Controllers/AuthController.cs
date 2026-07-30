using FluentValidation;
using HunarLink.Application.Features.Auth.DTOs;
using HunarLink.Application.Features.Auth.Services;
using HunarLink.Shared.Wrappers;
using Microsoft.AspNetCore.Mvc;

namespace HunarLink.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IValidator<LoginRequestDto> _loginValidator;
    private readonly IValidator<RegisterRequestDto> _registerValidator;
    private readonly IValidator<VerifyOtpRequestDto> _verifyOtpValidator;
    private readonly IValidator<ResendOtpRequestDto> _resendOtpValidator;
    private readonly IValidator<ForgotPasswordRequestDto> _forgotPasswordValidator;
    private readonly IValidator<ResetPasswordRequestDto> _resetPasswordValidator;

    public AuthController(
        IAuthService authService,
        IValidator<LoginRequestDto> loginValidator,
        IValidator<RegisterRequestDto> registerValidator,
        IValidator<VerifyOtpRequestDto> verifyOtpValidator,
        IValidator<ResendOtpRequestDto> resendOtpValidator,
        IValidator<ForgotPasswordRequestDto> forgotPasswordValidator,
        IValidator<ResetPasswordRequestDto> resetPasswordValidator)
    {
        _authService = authService;
        _loginValidator = loginValidator;
        _registerValidator = registerValidator;
        _verifyOtpValidator = verifyOtpValidator;
        _resendOtpValidator = resendOtpValidator;
        _forgotPasswordValidator = forgotPasswordValidator;
        _resetPasswordValidator = resetPasswordValidator;
    }

    /// <summary>Authenticates a user and returns an access token (SRS FR-1, UC-2).</summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(ApiResponse<LoginResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request, CancellationToken cancellationToken)
    {
        await _loginValidator.ValidateAndThrowAsync(request, cancellationToken);

        var result = await _authService.LoginAsync(request, cancellationToken);

        return Ok(ApiResponse<LoginResponseDto>.SuccessResponse(result, "Login successful."));
    }

    /// <summary>Creates an unverified account and sends an OTP (SRS FR-1, UC-1 steps 1-3).</summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(ApiResponse<RegisterResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterRequestDto request, CancellationToken cancellationToken)
    {
        await _registerValidator.ValidateAndThrowAsync(request, cancellationToken);

        var result = await _authService.RegisterAsync(request, cancellationToken);

        return Ok(ApiResponse<RegisterResponseDto>.SuccessResponse(result, "Account created. Enter the code we sent to verify it."));
    }

    /// <summary>Confirms the OTP and logs the newly verified user in (SRS FR-1, UC-1 steps 4-5 + UC-2).</summary>
    [HttpPost("verify-otp")]
    [ProducesResponseType(typeof(ApiResponse<LoginResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpRequestDto request, CancellationToken cancellationToken)
    {
        await _verifyOtpValidator.ValidateAndThrowAsync(request, cancellationToken);

        var result = await _authService.VerifyOtpAsync(request, cancellationToken);

        return Ok(ApiResponse<LoginResponseDto>.SuccessResponse(result, "Account verified."));
    }

    /// <summary>Issues a fresh OTP, subject to a cooldown (SRS UC-1 alternative flow: "OTP incorrect/expired → resend option offered").</summary>
    [HttpPost("resend-otp")]
    [ProducesResponseType(typeof(ApiResponse<ResendOtpResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ResendOtp([FromBody] ResendOtpRequestDto request, CancellationToken cancellationToken)
    {
        await _resendOtpValidator.ValidateAndThrowAsync(request, cancellationToken);

        var result = await _authService.ResendOtpAsync(request, cancellationToken);

        return Ok(ApiResponse<ResendOtpResponseDto>.SuccessResponse(result, "Code resent."));
    }

    /// <summary>Sends a 4-digit password-reset code to an existing account (SRS FR-1, wireframe w-forgot).</summary>
    [HttpPost("forgot-password")]
    [ProducesResponseType(typeof(ApiResponse<ForgotPasswordResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequestDto request, CancellationToken cancellationToken)
    {
        await _forgotPasswordValidator.ValidateAndThrowAsync(request, cancellationToken);

        var result = await _authService.ForgotPasswordAsync(request, cancellationToken);

        // Message is intentionally generic ("if that account exists…") so a
        // 200 here never confirms whether the identifier is registered.
        return Ok(ApiResponse<ForgotPasswordResponseDto>.SuccessResponse(
            result, "If that account exists, a reset code is on its way."));
    }

    /// <summary>Confirms the reset code and sets a new password (SRS FR-1).</summary>
    [HttpPost("reset-password")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequestDto request, CancellationToken cancellationToken)
    {
        await _resetPasswordValidator.ValidateAndThrowAsync(request, cancellationToken);

        await _authService.ResetPasswordAsync(request, cancellationToken);

        return Ok(ApiResponse<object>.SuccessResponse(null!, "Password updated. You can log in with your new password."));
    }
}



