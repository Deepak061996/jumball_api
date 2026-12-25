

using jumball.Models.Common;
using jumball.Models.DTOs;

namespace jumball.Services;

public interface IPlayerService
{
    Task<ApiResponse<string>> AddPlayerAsync(PlayerRequestDto request);

    Task<ApiResponse<string>> UpdatePlayerAsync(UpdatePlayerRequestDto request);

    Task<ApiResponse<PagedPlayersResponseDto>> GetPlayersPaginatedAsync(int page, int limit, string? search = null);

    Task<ApiResponse<string>> DeletePlayerAsync(int id);

}