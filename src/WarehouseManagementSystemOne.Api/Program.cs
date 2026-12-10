using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using WarehouseManagementSystemOne.Api.Data;
using WarehouseManagementSystemOne.Api.Data.Entities;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddOpenApi();
builder.Services.AddAppDbContext(builder.Configuration);

// Add JWT Authentication
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var key = Encoding.ASCII.GetBytes(jwtSettings["Secret"] ?? "WarehouseManagementSystemOne-SuperSecretKey-2025-Min32Chars!");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(key),
            ValidateIssuer = true,
            ValidIssuer = jwtSettings["Issuer"] ?? "WarehouseManagementSystemOne",
            ValidateAudience = true,
            ValidAudience = jwtSettings["Audience"] ?? "WarehouseManagementSystemOne",
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

// Add health checks
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseDeveloperExceptionPage();
}

// Apply migrations on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        logger.LogInformation("Applying database migrations...");
        await db.Database.MigrateAsync();
        logger.LogInformation("Database migrations applied successfully.");

        // Seed demo data
        await SeedDemoDataAsync(db, logger);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "An error occurred while migrating the database.");
        throw;
    }
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

// Health check endpoints
app.MapHealthChecks("/health");
app.MapGet("/health/live", () => Results.Ok(new { Status = "Alive", Timestamp = DateTime.UtcNow }))
    .WithName("LivenessCheck")
    .WithTags("Health");
app.MapGet("/health/ready", async (AppDbContext db) =>
{
    try
    {
        await db.Database.CanConnectAsync();
        return Results.Ok(new { Status = "Ready", Timestamp = DateTime.UtcNow });
    }
    catch
    {
        return Results.Problem("Database not ready", statusCode: 503);
    }
})
.WithName("ReadinessCheck")
.WithTags("Health");

// Auth endpoints
var authGroup = app.MapGroup("/api/auth").WithTags("Authentication");

authGroup.MapPost("/login", async (LoginRequest request, AppDbContext db, IConfiguration config) =>
{
    var user = await db.Users.FirstOrDefaultAsync(u => u.Email == request.Email && u.IsActive);
    
    if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
    {
        return Results.Unauthorized();
    }

    // Update last login
    user.LastLoginAt = DateTime.UtcNow;
    await db.SaveChangesAsync();

    // Get user roles
    var roles = await db.UserRoles
        .Where(ur => ur.UserId == user.Id)
        .Join(db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name)
        .ToListAsync();

    var token = GenerateJwtToken(user, roles, config);
    var refreshToken = GenerateRefreshToken();

    // Store refresh token
    var refreshTokenEntity = new RefreshToken
    {
        UserId = user.Id,
        Token = refreshToken,
        ExpiresAt = DateTime.UtcNow.AddDays(7),
        CreatedAt = DateTime.UtcNow
    };
    db.RefreshTokens.Add(refreshTokenEntity);
    await db.SaveChangesAsync();

    var response = new LoginResponse
    {
        Token = token,
        RefreshToken = refreshToken,
        User = new AuthUser
        {
            Id = user.Id.ToString(),
            Email = user.Email,
            FirstName = user.FirstName ?? "",
            LastName = user.LastName ?? "",
            Roles = roles.ToArray()
        },
        ExpiresAt = DateTime.UtcNow.AddHours(24)
    };

    return Results.Ok(response);
})
.WithName("Login")
.Produces<LoginResponse>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status401Unauthorized);

authGroup.MapPost("/refresh", async (RefreshRequest request, AppDbContext db, IConfiguration config) =>
{
    var storedToken = await db.RefreshTokens
        .Include(rt => rt.User)
        .FirstOrDefaultAsync(rt => rt.Token == request.RefreshToken && rt.RevokedAt == null && rt.ExpiresAt > DateTime.UtcNow);

    if (storedToken == null)
    {
        return Results.Unauthorized();
    }

    // Revoke old token
    storedToken.RevokedAt = DateTime.UtcNow;
    storedToken.ReplacedByToken = GenerateRefreshToken();

    // Get user roles
    var roles = await db.UserRoles
        .Where(ur => ur.UserId == storedToken.UserId)
        .Join(db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name)
        .ToListAsync();

    var newToken = GenerateJwtToken(storedToken.User, roles, config);
    var newRefreshToken = GenerateRefreshToken();

    var newRefreshTokenEntity = new RefreshToken
    {
        UserId = storedToken.UserId,
        Token = newRefreshToken,
        ExpiresAt = DateTime.UtcNow.AddDays(7),
        CreatedAt = DateTime.UtcNow
    };
    db.RefreshTokens.Add(newRefreshTokenEntity);
    await db.SaveChangesAsync();

    var response = new LoginResponse
    {
        Token = newToken,
        RefreshToken = newRefreshToken,
        User = new AuthUser
        {
            Id = storedToken.User.Id.ToString(),
            Email = storedToken.User.Email,
            FirstName = storedToken.User.FirstName ?? "",
            LastName = storedToken.User.LastName ?? "",
            Roles = roles.ToArray()
        },
        ExpiresAt = DateTime.UtcNow.AddHours(24)
    };

    return Results.Ok(response);
})
.WithName("RefreshToken")
.Produces<LoginResponse>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status401Unauthorized);

authGroup.MapPost("/logout", async (AppDbContext db, ClaimsPrincipal user) =>
{
    var userId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    if (!string.IsNullOrEmpty(userId) && Guid.TryParse(userId, out var guid))
    {
        var tokens = await db.RefreshTokens
            .Where(rt => rt.UserId == guid && rt.RevokedAt == null)
            .ToListAsync();
        
        foreach (var token in tokens)
        {
            token.RevokedAt = DateTime.UtcNow;
            token.ReasonRevoked = "User logout";
        }
        await db.SaveChangesAsync();
    }
    return Results.Ok(new { Message = "Logged out successfully" });
})
.RequireAuthorization()
.WithName("Logout")
.Produces(StatusCodes.Status200OK);

app.Run();

async Task SeedDemoDataAsync(AppDbContext db, ILogger logger)
{
    // Check if users already exist
    if (await db.Users.AnyAsync())
    {
        logger.LogInformation("Demo data already exists, skipping seed.");
        return;
    }

    logger.LogInformation("Seeding demo data...");

    // Create roles
    var adminRole = new Role { Name = "Admin", Description = "System Administrator" };
    var managerRole = new Role { Name = "Manager", Description = "Warehouse Manager" };
    var userRole = new Role { Name = "User", Description = "Standard User" };
    
    db.Roles.AddRange(adminRole, managerRole, userRole);
    await db.SaveChangesAsync();

    // Create demo users
    var adminUser = new User
    {
        Email = "admin@warehouse.com",
        PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"),
        FirstName = "Admin",
        LastName = "User",
        IsActive = true,
        EmailConfirmed = true
    };

    var managerUser = new User
    {
        Email = "manager@warehouse.com",
        PasswordHash = BCrypt.Net.BCrypt.HashPassword("Manager123!"),
        FirstName = "Warehouse",
        LastName = "Manager",
        IsActive = true,
        EmailConfirmed = true
    };

    var standardUser = new User
    {
        Email = "user@warehouse.com",
        PasswordHash = BCrypt.Net.BCrypt.HashPassword("User123!"),
        FirstName = "Standard",
        LastName = "User",
        IsActive = true,
        EmailConfirmed = true
    };

    db.Users.AddRange(adminUser, managerUser, standardUser);
    await db.SaveChangesAsync();

    // Assign roles
    db.UserRoles.AddRange(
        new UserRole { UserId = adminUser.Id, RoleId = adminRole.Id },
        new UserRole { UserId = adminUser.Id, RoleId = managerRole.Id },
        new UserRole { UserId = adminUser.Id, RoleId = userRole.Id },
        new UserRole { UserId = managerUser.Id, RoleId = managerRole.Id },
        new UserRole { UserId = managerUser.Id, RoleId = userRole.Id },
        new UserRole { UserId = standardUser.Id, RoleId = userRole.Id }
    );
    await db.SaveChangesAsync();

    logger.LogInformation("Demo data seeded successfully.");
}

string GenerateJwtToken(User user, List<string> roles, IConfiguration config)
{
    var jwtSettings = config.GetSection("JwtSettings");
    var key = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(jwtSettings["Secret"] ?? "WarehouseManagementSystemOne-SuperSecretKey-2025-Min32Chars!"));
    var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

    var claims = new List<Claim>
    {
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Name, user.Email),
        new Claim(ClaimTypes.Email, user.Email),
        new Claim("firstName", user.FirstName ?? ""),
        new Claim("lastName", user.LastName ?? "")
    };

    foreach (var role in roles)
    {
        claims.Add(new Claim(ClaimTypes.Role, role));
    }

    var token = new JwtSecurityToken(
        issuer: jwtSettings["Issuer"] ?? "WarehouseManagementSystemOne",
        audience: jwtSettings["Audience"] ?? "WarehouseManagementSystemOne",
        claims: claims,
        expires: DateTime.UtcNow.AddHours(24),
        signingCredentials: creds
    );

    return new JwtSecurityTokenHandler().WriteToken(token);
}

string GenerateRefreshToken()
{
    return Convert.ToBase64String(Guid.NewGuid().ToByteArray()) + Convert.ToBase64String(Guid.NewGuid().ToByteArray());
}

record LoginRequest(string Email, string Password, bool RememberMe = false);
record RefreshRequest(string RefreshToken);
record LoginResponse
{
    public string Token { get; init; } = string.Empty;
    public string RefreshToken { get; init; } = string.Empty;
    public AuthUser User { get; init; } = null!;
    public DateTime ExpiresAt { get; init; }
};
record AuthUser
{
    public string Id { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string[] Roles { get; init; } = Array.Empty<string>();
};