using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using jumball.Extensions;
using jumball.Models.Common;
using jumball.Services;
using jumball.Models.DTOs;
using System.Security.Claims;

namespace jumball.Controllers;

[Authorize]
[ApiController]
[Route("api/players")]
public class PlayerController : ControllerBase
{
    private readonly IPlayerService _playerService;
    private const string AdminEmail = "admin@jumball.com";

    public PlayerController(IPlayerService playerService)
    {
        _playerService = playerService;
    }

    // POST: /api/players/add-player
    [HttpPost("add-player")]
    public async Task<IActionResult> AddPlayer([FromForm] PlayerRequestDto request)
    {
        var email = User.FindFirst(ClaimTypes.Email)?.Value
                    ?? User.FindFirst("email")?.Value;

        if (!string.Equals(email, AdminEmail, StringComparison.OrdinalIgnoreCase))
           return StatusCode(403, ApiResponse<string>.ErrorResponse("Access denied. Only admin can add players.", 403));


        var result = await _playerService.AddPlayerAsync(request);
        return StatusCode(result.StatusCode, result);
    }


    // PUT: /api/players/update-player/{playerID}
    [HttpPut("update-player")]
    public async Task<IActionResult> UpdatePlayer([FromForm] UpdatePlayerRequestDto request)
    {
        var email = User.FindFirst(ClaimTypes.Email)?.Value
                    ?? User.FindFirst("email")?.Value;  
        if(!string.Equals(email, AdminEmail, StringComparison.OrdinalIgnoreCase))
        return StatusCode(403, ApiResponse<string>.ErrorResponse("Access denied. Only admin can add players.", 403));

        var result = await _playerService.UpdatePlayerAsync(request);
        return StatusCode(result.StatusCode,result);
    }

    // GET: /api/players?page=1&limit=5&search=messi
    [HttpGet]
    public async Task<IActionResult> GetPlayers(
    [FromQuery] int page = 1,
    [FromQuery] int limit = 10,
        [FromQuery] string? search = null)
{
    var result = await _playerService.GetPlayersPaginatedAsync(page, limit, search);
    return StatusCode(result.StatusCode, result);
}

    // DELETE: /api/players/delete-player/1
    [HttpDelete("delete-player/{id}")]
    public async Task<IActionResult> DeletePlayer(int id)
{
    var email = User.FindFirst(ClaimTypes.Email)?.Value
                ?? User.FindFirst("email")?.Value;

    if (!string.Equals(email, AdminEmail, StringComparison.OrdinalIgnoreCase))
    {
        return StatusCode(403, ApiResponse<string>.ErrorResponse("Access denied. Only admin can delete players.", 403));
    }

    var result = await _playerService.DeletePlayerAsync(id);
    return StatusCode(result.StatusCode, result);
}

}