namespace jumball.Models.DTOs;

public record RegisterRequestDto(string FullName, string EmailOrPhone, string Password);