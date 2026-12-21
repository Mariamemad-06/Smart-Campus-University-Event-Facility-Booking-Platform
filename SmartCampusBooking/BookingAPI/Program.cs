using BookingAPI.Data;
using BookingAPI.Models;
using BookingAPI.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Controllers
builder.Services.AddControllers();

// Existing SQL Server database

builder.Services.AddDbContext<BookingDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"))
    .UseSeeding((context, _) =>
    {
        string[] roleNames = { "Student", "Faculty", "Admin" };

        foreach (var roleName in roleNames)
        {
            if (!context.Set<BookingAPI.Models.Role>()
                .Any(r => r.RoleName == roleName))
            {
                context.Set<BookingAPI.Models.Role>().Add(
                    new BookingAPI.Models.Role
                    {
                        RoleName = roleName
                    });
            }
        }

        context.SaveChanges();
    })
    .UseAsyncSeeding(async (context, _, cancellationToken) =>
    {
        string[] roleNames = { "Student", "Faculty", "Admin" };

        foreach (var roleName in roleNames)
        {
            if (!await context.Set<BookingAPI.Models.Role>()
                .AnyAsync(r => r.RoleName == roleName,
                          cancellationToken))
            {
                context.Set<BookingAPI.Models.Role>().Add(
                    new BookingAPI.Models.Role
                    {
                        RoleName = roleName
                    });
            }
        }

        await context.SaveChangesAsync(cancellationToken);
    }));


// JWT authentication
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("JWT key is missing.");

var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("JWT issuer is missing.");

var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("JWT audience is missing.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(
                Convert.FromBase64String(jwtKey)),
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IFacilityService, FacilityService>();
builder.Services.AddScoped<EventService>();
builder.Services.AddScoped<ChatbotService>();

// Existing OpenAPI
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // Automatically create a local development Admin account
    using var scope = app.Services.CreateScope();

    var db = scope.ServiceProvider
        .GetRequiredService<BookingDbContext>();

    var adminEmail = app.Configuration["DevAdmin:Email"]
        ?.Trim().ToLowerInvariant();

    var adminPassword = app.Configuration["DevAdmin:Password"];

    if (!string.IsNullOrWhiteSpace(adminEmail) &&
        !string.IsNullOrWhiteSpace(adminPassword))
    {
        var adminRole = await db.Roles
            .SingleOrDefaultAsync(r => r.RoleName == "Admin");

        if (adminRole == null)
        {
            throw new InvalidOperationException(
                "Admin role missing. Run Update-Database first.");
        }

        var existingUser = await db.Users
            .FirstOrDefaultAsync(u => u.Email == adminEmail);

        if (existingUser == null)
        {
            var admin = new User
            {
                FullName = "System Administrator",
                Email = adminEmail,
                RoleId = adminRole.RoleId,
                CreatedAt = DateTime.UtcNow
            };

            var hasher = new PasswordHasher<User>();

            admin.PasswordHash =
                hasher.HashPassword(admin, adminPassword);

            db.Users.Add(admin);
            await db.SaveChangesAsync();

            Console.WriteLine("Admin account created successfully.");
        }
        else if (existingUser.RoleId != adminRole.RoleId)
        {
            Console.WriteLine(
                "Admin email already belongs to a non-Admin account.");
        }
    }
}

app.UseHttpsRedirection();

// Authentication must run before authorization
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

await app.RunAsync();
