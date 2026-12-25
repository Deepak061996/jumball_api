namespace jumball.Models.Entities;

public class Player
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public int? Year { get; set; }
    public bool IsSpecialPlayer { get; set; }
    public int? JerseyId { get; set; }
    public string? Color { get; set; }
    public string? Caption { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}