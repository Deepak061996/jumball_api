using jumball.Models.Entities;

namespace jumball.Models.DTOs;

public record RegisterRequestDto(string FullName, string EmailOrPhone, string Password);

public record LoginRequestDto(string EmailOrPhone, string Password);

public record OtpRequestDto(string EmailOrPhone, string OtpCode);

public record SendOtpDto(string EmailOrPhone);

public record PasswordResetRequestDto(string EmailOrPhone, string NewPassword);




public record UpdateProfileRequestDto(
    string FullName,
    string Email,
    string? Phone,
    IFormFile? ProfileImage, // Image optional hai
    string? Country,
    string? SkillLevel,
    string? Position,
    string? StyleOfPlay,
    string? WorldCup
);

// UserDto ke andar hi ek static method bana dein:
public record UserDto(
    int Id,
    string FullName,
    string? Email,
    string? Phone,
    string? Image,
    string? Country,
    string? SkillLevel,
    string? Position,
    string? StyleOfPlay,
    string? WorldCup,
    bool IsVerify
)
{
    public static UserDto FromUser(User user) => new(
        user.Id,
        user.FullName,
        user.Email,
        user.Phone,
        user.ProfileImage,
        user.Country,
        user.SkillLevel,
        user.Position,
        user.StyleOfPlay,
        user.WorldCup,
        user.IsVerify
    );
}

public record AuthResponseDto(
    string Token,
    UserDto User,
    AllMasterDataDto? Lists = null
);