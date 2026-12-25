using jumball.Models.Common;
using jumball.Models.DTOs;

namespace jumball.Services;

public interface IAuthService
{
    Task<ApiResponse<string>> RegisterAsync(RegisterRequestDto request);
    Task<ApiResponse<AuthResponseDto>> RegisterVerifyOtpAsync(OtpRequestDto request);
    Task<ApiResponse<AuthResponseDto>> GetProfileAsync(string userId, string? token);
    Task<ApiResponse<AuthResponseDto>> LoginAsync(LoginRequestDto request);

    Task<ApiResponse<string>> SendOtpAsync(SendOtpDto request);

    Task<ApiResponse<string>> OtpVerifyAsync(string emailOrPhone, string otpCode);

    Task<ApiResponse<string>> PasswordResetAsync(PasswordResetRequestDto request);

    Task<ApiResponse<AuthResponseDto>> UpdateProfileAsync(int userId, UpdateProfileRequestDto request, string? token = null);
    
}