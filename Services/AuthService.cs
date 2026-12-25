using System.Data;
using Dapper;
using jumball.Data;
using jumball.Models.Common;
using jumball.Models.DTOs;
using jumball.Models.Entities;
using MySqlConnector;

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
        try
        {
            using var db = _dbFactory.CreateConnection();
            string input = request.EmailOrPhone.Trim();
            bool isEmail = input.Contains("@");

            var existingUser = await db.QueryFirstOrDefaultAsync<User>(
                "sp_GetUserByEmailOrPhone",
                new { p_EmailOrPhone = input },
                commandType: CommandType.StoredProcedure
            );

            var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);
            var otp = new Random().Next(100000, 999999).ToString();
            DateTime expiry = DateTime.UtcNow.AddMinutes(5);

            if (existingUser != null)
            {
                if (existingUser.IsVerify)
                    return ApiResponse<string>.ErrorResponse("Account already exists. Please login.", 409);

                await db.ExecuteAsync(
                    "sp_UpdateUserOtp",
                    new { p_UserId = existingUser.Id, p_OtpCode = otp, p_OtpExpiryTime = expiry },
                    commandType: CommandType.StoredProcedure
                );
            }
            else
            {
                await db.ExecuteAsync(
                    "sp_RegisterUser",
                    new
                    {
                        p_FullName = request.FullName.Trim(),
                        p_Email = isEmail ? input : string.Empty,
                        p_Phone = isEmail ? string.Empty : input,
                        p_PasswordHash = passwordHash,
                        p_OtpCode = otp,
                        p_OtpExpiryTime = expiry
                    },
                    commandType: CommandType.StoredProcedure
                );
            }

            return ApiResponse<string>.SuccessResponse(null!, $"OTP sent successfully. Your OTP is: {otp}", 200);
        }
        catch (MySqlException ex) when (ex.Number == 1062)
        {
            return ApiResponse<string>.ErrorResponse("Account already exists with this email or phone.", 409);
        }
        catch (Exception ex)
        {
            return ApiResponse<string>.ErrorResponse($"Registration failed: {ex.Message}", 500);
        }
    }

    // 2. VERIFY OTP Registration FLOW
    public async Task<ApiResponse<AuthResponseDto>> RegisterVerifyOtpAsync(OtpRequestDto request)
    {
        try
        {
            using var db = _dbFactory.CreateConnection();
            string input = request.EmailOrPhone.Trim();

            var user = await db.QueryFirstOrDefaultAsync<User>(
                "sp_GetUserByEmailOrPhone",
                new { p_EmailOrPhone = input },
                commandType: CommandType.StoredProcedure
            );

            if (user == null)
                return ApiResponse<AuthResponseDto>.ErrorResponse("User not found.", 404);

            if (user.IsVerify)
                return ApiResponse<AuthResponseDto>.ErrorResponse("Account already verified. Please login.", 400);

            if (user.OtpCode != request.OtpCode || user.OtpExpiryTime < DateTime.UtcNow)
                return ApiResponse<AuthResponseDto>.ErrorResponse("Invalid or expired OTP.", 400);

            var newSecurityStamp = Guid.NewGuid().ToString();

            await db.ExecuteAsync(
                "sp_RegisterUserOtpVerify",
                new { p_UserId = user.Id, p_OtpCode = request.OtpCode, p_SecurityStamp = newSecurityStamp },
                commandType: CommandType.StoredProcedure
            );

            user.SecurityStamp = newSecurityStamp; // <-- Bug fix: Token mein naya SecurityStamp jayega

            var lists = await LoadAndMapMasterDataAsync(db, user);
            var token = GenerateJwtToken(user);
            var authResponse = new AuthResponseDto(token, UserDto.FromUser(user), lists);

            return ApiResponse<AuthResponseDto>.SuccessResponse(authResponse, "OTP verified successfully.", 200);
        }
        catch (Exception ex)
        {
            return ApiResponse<AuthResponseDto>.ErrorResponse($"OTP verification failed: {ex.Message}", 500);
        }
    }

    // 3. GET PROFILE FLOW
    public async Task<ApiResponse<AuthResponseDto>> GetProfileAsync(string userId, string? token)
    {
        try
        {
            if (string.IsNullOrEmpty(token))
                return ApiResponse<AuthResponseDto>.ErrorResponse("Token is required.", 401);

            using var db = _dbFactory.CreateConnection();

            var user = await db.QueryFirstOrDefaultAsync<User>(
                "sp_GetUserById",
                new { p_UserId = userId },
                commandType: CommandType.StoredProcedure
            );

            if (user == null)
                return ApiResponse<AuthResponseDto>.ErrorResponse("User not found.", 404);

            var lists = await LoadAndMapMasterDataAsync(db, user);
            var authResponse = new AuthResponseDto(token, UserDto.FromUser(user), lists);

            return ApiResponse<AuthResponseDto>.SuccessResponse(authResponse, "Profile retrieved successfully.", 200);
        }
        catch (Exception ex)
        {
            return ApiResponse<AuthResponseDto>.ErrorResponse($"Failed to retrieve profile: {ex.Message}", 500);
        }
    }

    // 4. LOGIN FLOW
    public async Task<ApiResponse<AuthResponseDto>> LoginAsync(LoginRequestDto request)
    {
        try
        {
            using var db = _dbFactory.CreateConnection();
            string input = request.EmailOrPhone.Trim();

            var user = await db.QueryFirstOrDefaultAsync<User>(
                "sp_GetUserByEmailOrPhone",
                new { p_EmailOrPhone = input },
                commandType: CommandType.StoredProcedure
            );

            if (user == null)
                return ApiResponse<AuthResponseDto>.ErrorResponse("User not found.", 404);

            if (!user.IsVerify)
                return ApiResponse<AuthResponseDto>.ErrorResponse("Account not verified. Please verify your account.", 400);

            if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
                return ApiResponse<AuthResponseDto>.ErrorResponse("Invalid password.", 400);

            var newSecurityStamp = Guid.NewGuid().ToString();

            await db.ExecuteAsync(
                "sp_UpdateSecurityStamp",
                new { p_UserId = user.Id, p_SecurityStamp = newSecurityStamp },
                commandType: CommandType.StoredProcedure
            );

            user.SecurityStamp = newSecurityStamp;

            var lists = await LoadAndMapMasterDataAsync(db, user);
            var token = GenerateJwtToken(user);
            var authResponse = new AuthResponseDto(token, UserDto.FromUser(user), lists);

            return ApiResponse<AuthResponseDto>.SuccessResponse(authResponse, "Login successful.", 200);
        }
        catch (Exception ex)
        {
            return ApiResponse<AuthResponseDto>.ErrorResponse($"Login failed: {ex.Message}", 500);
        }
    }

    // 5. Send OTP for Forgot Password
    public async Task<ApiResponse<string>> SendOtpAsync(SendOtpDto request)
    {
        try
        {
            using var db = _dbFactory.CreateConnection();
            string input = request.EmailOrPhone.Trim();

            var user = await db.QueryFirstOrDefaultAsync<User>(
                "sp_GetUserByEmailOrPhone",
                new { p_EmailOrPhone = input },
                commandType: CommandType.StoredProcedure
            );

            if (user == null)
                return ApiResponse<string>.ErrorResponse("User not found.", 404);

            if (!user.IsVerify)
                return ApiResponse<string>.ErrorResponse("Account not verified. Please verify your account.", 400);

            var otp = new Random().Next(100000, 999999).ToString();
            DateTime expiry = DateTime.UtcNow.AddMinutes(5);

            await db.ExecuteAsync(
                "sp_UpdateUserOtp",
                new { p_UserId = user.Id, p_OtpCode = otp, p_OtpExpiryTime = expiry },
                commandType: CommandType.StoredProcedure
            );

            return ApiResponse<string>.SuccessResponse(null!, $"OTP sent successfully. Your OTP is: {otp}", 200);
        }
        catch (Exception ex)
        {
            return ApiResponse<string>.ErrorResponse($"Failed to send OTP: {ex.Message}", 500);
        }
    }

    // 6. Verify OTP for Forgot Password
    public async Task<ApiResponse<string>> OtpVerifyAsync(string emailOrPhone, string otpCode)
    {
        try
        {
            using var db = _dbFactory.CreateConnection();
            string input = emailOrPhone.Trim();

            var user = await db.QueryFirstOrDefaultAsync<User>(
                "sp_GetUserByEmailOrPhone",
                new { p_EmailOrPhone = input },
                commandType: CommandType.StoredProcedure
            );

            if (user == null)
                return ApiResponse<string>.ErrorResponse("User not found.", 404);

            if (user.OtpCode != otpCode || user.OtpExpiryTime < DateTime.UtcNow)
                return ApiResponse<string>.ErrorResponse("Invalid or expired OTP.", 400);

            await db.ExecuteAsync(
                "sp_ClearUserOtp",
                new { p_UserId = user.Id },
                commandType: CommandType.StoredProcedure
            );

            return ApiResponse<string>.SuccessResponse(null!, "OTP verified successfully.", 200);
        }
        catch (Exception ex)
        {
            return ApiResponse<string>.ErrorResponse($"OTP verification failed: {ex.Message}", 500);
        }
    }

    // 7. Password Reset
    public async Task<ApiResponse<string>> PasswordResetAsync(PasswordResetRequestDto request)
    {
        try
        {
            using var db = _dbFactory.CreateConnection();
            string input = request.EmailOrPhone.Trim();

            var user = await db.QueryFirstOrDefaultAsync<User>(
                "sp_GetUserByEmailOrPhone",
                new { p_EmailOrPhone = input },
                commandType: CommandType.StoredProcedure
            );

            if (user == null)
                return ApiResponse<string>.ErrorResponse("User not found.", 404);

            var newPasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);

            await db.ExecuteAsync(
                "sp_UpdateUserPassword",
                new { p_UserId = user.Id, p_NewPasswordHash = newPasswordHash },
                commandType: CommandType.StoredProcedure
            );

            return ApiResponse<string>.SuccessResponse(null!, "Password reset successfully.", 200);
        }
        catch (Exception ex)
        {
            return ApiResponse<string>.ErrorResponse($"Password reset failed: {ex.Message}", 500);
        }
    }

    // 8. User Profile Update
    public async Task<ApiResponse<AuthResponseDto>> UpdateProfileAsync(int userId, UpdateProfileRequestDto request, string? token = null)
    {
        string? filePath = null;
        string? imagePath = null;

        try
        {
            if (request.ProfileImage != null && request.ProfileImage.Length > 0)
            {
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
                var extension = Path.GetExtension(request.ProfileImage.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(extension))
                    return ApiResponse<AuthResponseDto>.ErrorResponse("Only .jpg, .jpeg, .png, and .webp images are allowed.", 400);

                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                var fileName = $"{Guid.NewGuid()}{extension}";
                filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await request.ProfileImage.CopyToAsync(stream);
                }

                imagePath = $"/uploads/{fileName}";
            }

            using var db = _dbFactory.CreateConnection();
            var rowsAffected = await db.ExecuteScalarAsync<int>(
                "sp_UpdateUserProfile",
                new
                {
                    p_Id = userId,
                    p_FullName = request.FullName.Trim(),
                    p_Email = request.Email.Trim(),
                    p_Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
                    p_ProfileImage = imagePath,
                    p_Country = request.Country,
                    p_SkillLevel = request.SkillLevel,
                    p_Position = request.Position,
                    p_StyleOfPlay = request.StyleOfPlay,
                    p_WorldCup = request.WorldCup
                },
                commandType: CommandType.StoredProcedure
            );

            if (rowsAffected == 0)
            {
                if (filePath != null && File.Exists(filePath))
                    File.Delete(filePath);

                return ApiResponse<AuthResponseDto>.ErrorResponse("User not found or no changes made.", 404);
            }

            var profileResponse = await GetProfileAsync(userId.ToString(), token);
            if (!profileResponse.Success)
                return profileResponse;

            return ApiResponse<AuthResponseDto>.SuccessResponse(
                profileResponse.Data,
                "Profile updated successfully.",
                200
            );
        }
        catch (MySqlException ex) when (ex.Number == 1062)
        {
            if (filePath != null && File.Exists(filePath))
                File.Delete(filePath);

            return ApiResponse<AuthResponseDto>.ErrorResponse("Email or phone is already in use by another account.", 409);
        }
        catch (Exception ex)
        {
            if (filePath != null && File.Exists(filePath))
                File.Delete(filePath);

            return ApiResponse<AuthResponseDto>.ErrorResponse($"Profile update failed: {ex.Message}", 500);
        }
    }

    // Helper: Master Data Load aur User Mapping (duplicate code khatam)
    private async Task<AllMasterDataDto> LoadAndMapMasterDataAsync(IDbConnection db, User user)
    {
        using var multi = await db.QueryMultipleAsync(
            "sp_GetAllMasterData",
            commandType: CommandType.StoredProcedure
        );

        var countries = (await multi.ReadAsync<CountryDto>()).ToList();
        var skillLevels = (await multi.ReadAsync<LookupDto>()).ToList();
        var positions = (await multi.ReadAsync<LookupDto>()).ToList();
        var stylesOfPlay = (await multi.ReadAsync<LookupDto>()).ToList();
        var worldCups = (await multi.ReadAsync<LookupDto>()).ToList();

        user.Country = countries.FirstOrDefault(x => x.Id.ToString() == user.Country)?.Name ?? user.Country;
        user.SkillLevel = skillLevels.FirstOrDefault(x => x.Id.ToString() == user.SkillLevel)?.Name ?? user.SkillLevel;
        user.Position = positions.FirstOrDefault(x => x.Id.ToString() == user.Position)?.Name ?? user.Position;
        user.StyleOfPlay = stylesOfPlay.FirstOrDefault(x => x.Id.ToString() == user.StyleOfPlay)?.Name ?? user.StyleOfPlay;
        user.WorldCup = worldCups.FirstOrDefault(x => x.Id.ToString() == user.WorldCup)?.Name ?? user.WorldCup;

        return new AllMasterDataDto(countries, skillLevels, positions, stylesOfPlay, worldCups);
    }

    // 9. JWT Token Generation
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
                new System.Security.Claims.Claim("phone", user.Phone ?? string.Empty),
                new System.Security.Claims.Claim("security_stamp", user.SecurityStamp ?? string.Empty)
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