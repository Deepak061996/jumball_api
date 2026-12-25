using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace jumball.Models.DTOs;

public record PlayerRequestDto
{
    [Required(ErrorMessage = "Player name is required.")]
    public string Name { get; set; } = string.Empty;
    public IFormFile? Image { get; set; }
    public int? Year { get; set; }
    public bool IsSpecialPlayer { get; set; }
    public int? JerseyId { get; set; }
    public string? Color { get; set; }
    public string? Captain { get; set; }
}


public record UpdatePlayerRequestDto
{
    [Required(ErrorMessage = "Player ID is required.")]
    public int Id { get; set; }

    [Required(ErrorMessage = "Player name is required.")]
    public string Name { get; set; } = string.Empty;

    public IFormFile? Image { get; set; }
    public int? Year { get; set; }
    public bool IsSpecialPlayer { get; set; }
    public int? JerseyId { get; set; }
    public string? Color { get; set; }
    public string? Captain { get; set; }
}



public record PlayerDto(
    int Id,
    string Name,
    string? ImageUrl,
    int? Year,
    bool IsSpecialPlayer,
    int? JerseyId,
    string? Color,
    string? Captain,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

public record PagedPlayersResponseDto(
    int CurrentPage,
    int PageSize,
    int TotalRecords,
    int TotalPages,
    List<PlayerDto> Players
);


public record PlayerResponseDto(
    int Id,
    string Name,
    string? ImageUrl,
    int? Year,
    bool IsSpecialPlayer,
    int? JerseyId,
    string? Color,
    string? Captain,
    DateTime CreatedAt,
    DateTime UpdatedAt
);