

using Dapper;
using jumball.Data;
using jumball.Models.Common;
using jumball.Models.DTOs;
using jumball.Models.Entities;

namespace jumball.Services;

public class AuthService : IAuthService
{


    private readonly IDbConnectionFactory _dbFactory;
    private readonly IConfiguration _config;

    public AuthService(IDbConnectionFactory dbFactory, IConfiguration config)
    {
        _dbFactory = dbFactory;
        _config = config;
    }


    // 1. REGISTER FLOW
    public async Task<ApiResponse<string>> RegisterAsync(RegisterRequestDto request)
    {
        using var db = _dbFactory.CreateConnection();
        string input = request.EmailOrPhone.Trim();
        bool isEmail = input.Contains("@");

        var existingUser = await db.QueryFirstOrDefaultAsync<User>(
            "sp_GetUserByEmailOrPhone",
            new { p_EmailOrPhone = input },
            commandType: System.Data.CommandType.StoredProcedure
        );
         var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);
         var otp = new Random().Next(100000, 999999).ToString();
         DateTime expiry = DateTime.UtcNow.AddMinutes(5);
        if (existingUser != null)
        {
            if (existingUser.IsVerify)
            return ApiResponse<string>.ErrorResponse("Account already exists. Please login.", 400);
            // Update OTP and expiry for existing unverified user
                await db.ExecuteAsync(
                    "sp_UpdateUserOtp",
                    new { p_UserId = existingUser.Id, p_OtpCode = otp, p_OtpExpiryTime = expiry },
                    commandType: System.Data.CommandType.StoredProcedure
                );
        }
        else
        {
            await db.ExecuteAsync(
                "sp_RegisterUser",
                new { p_FullName = request.FullName,
                 p_Email = isEmail ? input : string.Empty, 
                 p_Phone = isEmail ? string.Empty : input, 
                 p_PasswordHash = passwordHash,
                 p_OtpCode = otp, 
                 p_OtpExpiryTime = expiry},
                commandType: System.Data.CommandType.StoredProcedure
            );
        }
        return ApiResponse<string>.SuccessResponse(null!, $"OTP sent successfully. Your OTP is: {otp}", 200);
    }
}