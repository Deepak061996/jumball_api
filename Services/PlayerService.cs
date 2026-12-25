using System.Data;
using Dapper;
using jumball.Data;
using jumball.Models.Common;
using jumball.Models.DTOs;
using MySqlConnector;

namespace jumball.Services;

public class PlayerService : IPlayerService
{
    private readonly IDbConnectionFactory _dbFactory;
    private readonly IConfiguration _configuration;

    public PlayerService(IDbConnectionFactory db, IConfiguration configuration)
    {
        _dbFactory = db;
        _configuration = configuration;
    }

    // 1. Add a new player
    public async Task<ApiResponse<string>> AddPlayerAsync(PlayerRequestDto request)
    {
        string? filePath = null;
        string? imagePath = null;

        try
        {
            if (request.Image != null && request.Image.Length > 0)
            {
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
                var extension = Path.GetExtension(request.Image.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(extension))
                    return ApiResponse<string>.ErrorResponse("Only .jpg, .jpeg, .png, and .webp images are allowed.", 400);

                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "players");
                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                var fileName = $"{Guid.NewGuid()}{extension}";
                filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await request.Image.CopyToAsync(stream);
                }

                imagePath = $"/images/players/{fileName}";
            }

            using var db = _dbFactory.CreateConnection();
            await db.ExecuteAsync(
                "sp_InsertPlayer",
                new
                {
                    p_Name = request.Name,
                    p_ImageUrl = imagePath,
                    p_Year = request.Year,
                    p_IsSpecialPlayer = request.IsSpecialPlayer,
                    p_JerseyId = request.JerseyId,
                    p_Color = request.Color,
                    p_Captain = request.Captain
                },
                commandType: CommandType.StoredProcedure
            );

            return ApiResponse<string>.SuccessResponse(null, "Player added successfully.", 200);
        }
        catch (MySqlException ex) when (ex.SqlState == "45000")
        {
            if (filePath != null && File.Exists(filePath))
                File.Delete(filePath);

            return ApiResponse<string>.ErrorResponse(ex.Message, 409);
        }
        catch (MySqlException ex) when (ex.Number == 1062)
        {
            if (filePath != null && File.Exists(filePath))
                File.Delete(filePath);

            return ApiResponse<string>.ErrorResponse("This player already exists.", 409);
        }
        catch (Exception ex)
        {
            if (filePath != null && File.Exists(filePath))
                File.Delete(filePath);

            return ApiResponse<string>.ErrorResponse($"Failed to add player: {ex.Message}", 500);
        }
    }

    // 2. Update an existing player
    public async Task<ApiResponse<string>> UpdatePlayerAsync(UpdatePlayerRequestDto request)
    {
        string? filePath = null;
        string? imagePath = null;

        try
        {
            if (request.Image != null && request.Image.Length > 0)
            {
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
                var extension = Path.GetExtension(request.Image.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(extension))
                    return ApiResponse<string>.ErrorResponse("Invalid image format.", 400);

                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "players");
                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                var fileName = $"{Guid.NewGuid()}{extension}";
                filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await request.Image.CopyToAsync(stream);
                }

                imagePath = $"/images/players/{fileName}";
            }

            using var db = _dbFactory.CreateConnection();
            var rowsAffected = await db.ExecuteAsync(
                "sp_UpdatePlayer",
                new
                {
                    p_Id = request.Id,
                    p_Name = request.Name,
                    p_ImageUrl = imagePath,
                    p_Year = request.Year,
                    p_IsSpecialPlayer = request.IsSpecialPlayer,
                    p_JerseyId = request.JerseyId,
                    p_Color = request.Color,
                    p_Captain = request.Captain
                },
                commandType: CommandType.StoredProcedure
            );

            if (rowsAffected == 0)
            {
                if (filePath != null && File.Exists(filePath))
                    File.Delete(filePath);

                return ApiResponse<string>.ErrorResponse("Player not found.", 404);
            }

            return ApiResponse<string>.SuccessResponse(null, "Player updated successfully.", 200);
        }
        catch (MySqlException ex) when (ex.SqlState == "45000")
        {
            if (filePath != null && File.Exists(filePath))
                File.Delete(filePath);

            int statusCode = ex.Message.Contains("not found", StringComparison.OrdinalIgnoreCase) ? 404 : 409;
            return ApiResponse<string>.ErrorResponse(ex.Message, statusCode);
        }
        catch (MySqlException ex) when (ex.Number == 1062)
        {
            if (filePath != null && File.Exists(filePath))
                File.Delete(filePath);

            return ApiResponse<string>.ErrorResponse("Another player with the same details already exists.", 409);
        }
        catch (Exception ex)
        {
            if (filePath != null && File.Exists(filePath))
                File.Delete(filePath);

            return ApiResponse<string>.ErrorResponse($"Failed to update player: {ex.Message}", 500);
        }
    }

    
    
    // 3. Get players with pagination & optional search
    public async Task<ApiResponse<PagedPlayersResponseDto>> GetPlayersPaginatedAsync(int page, int limit, string? search = null)
{
    try
    {
        if (page < 1) page = 1;
        if (limit < 1) limit = 10;
        if (limit > 100) limit = 100; // Max safety limit

        using var db = _dbFactory.CreateConnection();
        using var multi = await db.QueryMultipleAsync(
            "sp_GetPlayersPaginated",
            new
            {
                p_Page = page,
                p_Limit = limit,
                p_Search = string.IsNullOrWhiteSpace(search) ? null : search.Trim()
            },
            commandType: CommandType.StoredProcedure
        );

        var totalRecords = await multi.ReadFirstOrDefaultAsync<int>();
        var players = (await multi.ReadAsync<PlayerDto>()).ToList();
        var totalPages = (int)Math.Ceiling((double)totalRecords / limit);

        var pagedResponse = new PagedPlayersResponseDto(
            CurrentPage: page,
            PageSize: limit,
            TotalRecords: totalRecords,
            TotalPages: totalPages,
            Players: players
        );

        return ApiResponse<PagedPlayersResponseDto>.SuccessResponse(pagedResponse, "Players retrieved successfully.", 200);
    }
    catch (Exception ex)
    {
        return ApiResponse<PagedPlayersResponseDto>.ErrorResponse($"Failed to retrieve players: {ex.Message}", 500);
    }
}


 // 4. Delete a player (and remove their image file)
    public async Task<ApiResponse<string>> DeletePlayerAsync(int id)
{
    try
    {
        if (id <= 0)
            return ApiResponse<string>.ErrorResponse("Invalid player ID.", 400);

        using var db = _dbFactory.CreateConnection();
        var imageUrl = await db.QueryFirstOrDefaultAsync<string?>(
            "sp_DeletePlayer",
            new { p_Id = id },
            commandType: CommandType.StoredProcedure
        );

        // Agar player ki image saved thi to wwwroot se delete kar do
        if (!string.IsNullOrWhiteSpace(imageUrl))
        {
            var relativePath = imageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", relativePath);

            if (File.Exists(filePath))
                File.Delete(filePath);
        }

        return ApiResponse<string>.SuccessResponse(null, "Player deleted successfully.", 200);
    }
    catch (MySqlException ex) when (ex.SqlState == "45000")
    {
        return ApiResponse<string>.ErrorResponse(ex.Message, 404);
    }
    catch (Exception ex)
    {
        return ApiResponse<string>.ErrorResponse($"Failed to delete player: {ex.Message}", 500);
    }
}


}