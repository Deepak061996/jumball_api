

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

    // 2. VERIFY OTP Registration FLOW
    public async Task<ApiResponse<AuthResponseDto>> RegisterVerifyOtpAsync(OtpRequestDto request)
    {
        using var db = _dbFactory.CreateConnection();
        string input = request.EmailOrPhone.Trim();
        bool isEmail = input.Contains("@");

        var user = await db.QueryFirstOrDefaultAsync<User>(
            "sp_GetUserByEmailOrPhone",
            new { p_EmailOrPhone = input },
            commandType: System.Data.CommandType.StoredProcedure
        );

        if (user == null)
        {
            return ApiResponse<AuthResponseDto>.ErrorResponse("User not found.", 404);
        }

        if (user.IsVerify)
        {
            return ApiResponse<AuthResponseDto>.ErrorResponse("Account already verified. Please login.", 400);
        }

        if (user.OtpCode != request.OtpCode || user.OtpExpiryTime < DateTime.UtcNow)
        {
            return ApiResponse<AuthResponseDto>.ErrorResponse("Invalid or expired OTP.", 400);
        }

        // Mark user as verified
        await db.ExecuteAsync(
            "sp_RegisterUserOtpVerify",
            new { p_UserId = user.Id , p_OtpCode = request.OtpCode, p_SecurityStamp = user.SecurityStamp },
            commandType: System.Data.CommandType.StoredProcedure
        );

        // Generate JWT token
        var token = GenerateJwtToken(user);

        var userDto = UserDto.FromUser(user);

        var authResponse = new AuthResponseDto(token, userDto);

        return ApiResponse<AuthResponseDto>.SuccessResponse(authResponse, "OTP verified successfully.", 200);
    }


    private string GenerateJwtToken(User user)
{
    var tokenHandler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
    var key = System.Text.Encoding.ASCII.GetBytes(_config["JwtSettings:Key"]!);

    var tokenDescriptor = new Microsoft.IdentityModel.Tokens.SecurityTokenDescriptor
    {
        Subject = new System.Security.Claims.ClaimsIdentity(new[]
        {
            new System.Security.Claims.Claim("id", user.Id.ToString()),
            new System.Security.Claims.Claim("email", user.Email ?? string.Empty),
            new System.Security.Claims.Claim("phone", user.Phone ?? string.Empty)
        }),
        Issuer = _config["JwtSettings:Issuer"],
        Audience = _config["JwtSettings:Audience"],
        Expires = DateTime.UtcNow.AddDays(7),
        SigningCredentials = new Microsoft.IdentityModel.Tokens.SigningCredentials(
            new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(key),
            Microsoft.IdentityModel.Tokens.SecurityAlgorithms.HmacSha256Signature
        )
    };

    var token = tokenHandler.CreateToken(tokenDescriptor);
    return tokenHandler.WriteToken(token);
}
}