using System.Security.Claims;
using System.Text;
using Dapper;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using jumball.Data;
using jumball.Models.Common;
using jumball.Services;
using Swashbuckle.AspNetCore.SwaggerGen;

var builder = WebApplication.CreateBuilder(args);

// 1. Services Register Karein (DI Container)
builder.Services.AddSingleton<IDbConnectionFactory, DbConnectionFactory>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IPlayerService, PlayerService>();

// 2. JWT Authentication Setup (Single-Device SecurityStamp check ke saath)
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = Encoding.UTF8.GetBytes(jwtSettings["Key"]!);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings["Issuer"],
            ValidAudience = jwtSettings["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(secretKey)
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var dbFactory = context.HttpContext.RequestServices.GetRequiredService<IDbConnectionFactory>();
                var userIdStr = context.Principal?.FindFirst("id")?.Value;
                var tokenStamp = context.Principal?.FindFirst("security_stamp")?.Value;

                if (!int.TryParse(userIdStr, out int userId) || string.IsNullOrEmpty(tokenStamp))
                {
                    context.Fail("Unauthorized: Invalid token claims.");
                    return;
                }

                using var db = dbFactory.CreateConnection();
                var dbStamp = await db.QueryFirstOrDefaultAsync<string>(
                    "SELECT SecurityStamp FROM Users WHERE Id = @Id",
                    new { Id = userId }
                );

                if (string.IsNullOrEmpty(dbStamp) || dbStamp != tokenStamp)
                {
                    context.Fail("Session expired. Another login detected on a different device.");
                }
            },
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = 401;
                context.Response.ContentType = "application/json";

                var message = context.AuthenticateFailure is SecurityTokenExpiredException
                    ? "Token expired. Please login again."
                    : context.AuthenticateFailure?.Message
                      ?? "Unauthorized. Invalid or missing token.";

                var response = ApiResponse<string>.ErrorResponse(message, 401);
                await context.Response.WriteAsJsonAsync(response);
            }
        };
    });

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
// builder.Services.AddOpenApi();

var app = builder.Build();

// Swagger UI enable (Local + Render dono par chalega)
app.UseSwagger();
app.UseSwaggerUI();

// Configure the HTTP request pipeline.
// if (app.Environment.IsDevelopment())
// {
//     app.MapOpenApi();
// }

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseAuthentication();  
app.UseAuthorization();

app.MapControllers();

app.Run();