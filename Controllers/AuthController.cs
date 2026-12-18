

using jumball.Extensions;
using jumball.Models.Common;
using jumball.Models.DTOs;
using jumball.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace jumball.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequestDto request)
    {
        var result = await _authService.RegisterAsync(request);
        return StatusCode(result.StatusCode, result);
    }

    [HttpPost("register/verify-otp")]
    public async Task<IActionResult> RegisterVerifyOtp([FromBody] OtpRequestDto request)
    {
        var result = await _authService.RegisterVerifyOtpAsync(request);
        return StatusCode(result.StatusCode, result);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
    {
        var result = await _authService.LoginAsync(request);
        return StatusCode(result.StatusCode, result);
    }

    [HttpPost("send-otp")]
    public async Task<IActionResult> SendOtp([FromBody] OtpRequestDto request)
    {
        var result = await _authService.SendOtpAsync(request);
        return StatusCode(result.StatusCode, result);
    }

    [HttpPost("verify-otp")]
    public async Task<IActionResult> OtpVerify([FromBody] OtpRequestDto request)
    {
        var result = await _authService.OtpVerifyAsync(request.EmailOrPhone, request.OtpCode);
        return StatusCode(result.StatusCode, result);
    }

    [HttpPost("password-reset")]
    public async Task<IActionResult> PasswordReset([FromBody] PasswordResetRequestDto request)
    {
        var result = await _authService.PasswordResetAsync(request);
        return StatusCode(result.StatusCode, result);
    }

}