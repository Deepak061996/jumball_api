using System.Security.Claims;
using System.Text;
using Dapper;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using jumball.Data;
using jumball.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. Services Register Karein (DI Container)
builder.Services.AddSingleton<IDbConnectionFactory, DbConnectionFactory>();
builder.Services.AddScoped<IAuthService, AuthService>();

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
            }
        };
    });

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseAuthentication(); // <-- Authorization se pehle hona zaroori hai
app.UseAuthorization();

app.MapControllers();

app.Run();