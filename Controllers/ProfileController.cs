using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using jumball.Extensions;
using jumball.Models.Common;
using jumball.Services;
using jumball.Models.DTOs;

namespace jumball.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")] // Route: /api/profile
public class ProfileController : ControllerBase
{
    private readonly IAuthService _authService;

    public ProfileController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpGet]// GET /api/profile
    public async Task<IActionResult> GetProfile()
    {
        var userId = User.GetUserId();
        var userIdString = userId?.ToString();
        if (userIdString == null)
            return Unauthorized(ApiResponse<string>.ErrorResponse("Invalid token.", 401));

        var token = Request.GetBearerToken();
        var result = await _authService.GetProfileAsync(userIdString, token);
        return StatusCode(result.StatusCode, result);
    }


    [HttpPut] // PUT /api/profile
    public async Task<IActionResult> UpdateProfile([FromForm] UpdateProfileRequestDto request)
    {
    var userId = User.GetUserId();
    if (userId == null)
        return Unauthorized(ApiResponse<string>.ErrorResponse("Invalid token.", 401));

    var token = Request.GetBearerToken();
    var result = await _authService.UpdateProfileAsync(userId.Value, request, token);
    return StatusCode(result.StatusCode, result);
    }
}