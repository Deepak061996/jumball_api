

using jumball.Models.DTOs;
using jumball.Services;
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
}