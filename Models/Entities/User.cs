namespace jumball.Models.Entities;

public class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsVerify { get; set; }
    public string? OtpCode { get; set; }
    public DateTime? OtpExpiryTime { get; set; }
    public string SecurityStamp { get; set; } = string.Empty;

    // Profile Fields
    public string? ProfileImage { get; set; }
    public string? Country { get; set; }
    public string? SkillLevel { get; set; }
    public string? Position { get; set; }
    public string? StyleOfPlay { get; set; }
    public string? WorldCup { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}