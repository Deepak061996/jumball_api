using jumball.Models.Common;
using jumball.Models.DTOs;

namespace jumball.Services;

public interface IAuthService
{
    Task<ApiResponse<string>> RegisterAsync(RegisterRequestDto request);

}