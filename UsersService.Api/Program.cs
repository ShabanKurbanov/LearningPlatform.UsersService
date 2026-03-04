using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using UsersService.Api.Middleware;
using UsersService.Infrastructure;
using UsersService.Infrastructure.Identity;
using UsersService.Infrastructure.Persistence;
using Swashbuckle.AspNetCore.SwaggerGen;

var builder = WebApplication.CreateBuilder(args);

// ── Infrastructure (DbContext, Identity, Services) ──────────────────────────
builder.Services.AddInfrastructure(builder.Configuration);

// ── JWT Authentication ───────────────────────────────────────────────────────
var jwtSection = builder.Configuration.GetSection("Jwt");
var secret     = jwtSection.GetValue<string>("Secret")!;
var key        = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));

builder.Services.AddAuthentication(opts =>
{
    opts.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    opts.DefaultChallengeScheme    = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(opts =>
{
    opts.RequireHttpsMetadata = false;
    opts.SaveToken            = true;
    opts.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer           = true,
        ValidateAudience         = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer              = jwtSection["Issuer"],
        ValidAudience            = jwtSection["Audience"],
        IssuerSigningKey         = key,
    };
});

// ── Authorization policies ────────────────────────────────────────────────────
// ПАТТЕРН: Policy-based Authorization — правила вынесены в политики, а не разбросаны по контроллерам.
builder.Services.AddAuthorization(opts =>
{
    opts.AddPolicy("AdminOnly",       p => p.RequireRole("Admin"));
    opts.AddPolicy("ModeratorOrAbove", p => p.RequireRole("Admin", "Moderator"));
    opts.AddPolicy("TeacherOrAbove",  p => p.RequireRole("Admin", "Moderator", "Teacher"));
});

// ── Swagger с поддержкой Bearer-токенов ─────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title   = "LearningPlatform — Users Service",
        Version = "v1",
        Description = "Микросервис управления пользователями учебной платформы",
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name         = "Authorization",
        Type         = SecuritySchemeType.Http,
        Scheme       = "Bearer",
        BearerFormat = "JWT",
        In           = ParameterLocation.Header,
        Description  = "Введите JWT токен: Bearer {token}",
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// ── Database migration + Seed ─────────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var services    = scope.ServiceProvider;
    var db          = services.GetRequiredService<AppDbContext>();
    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

    await db.Database.EnsureCreatedAsync();

    // Создаём роли
    string[] roles = { "Admin", "Moderator", "Teacher", "User" };
    foreach (var role in roles)
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole(role));

    // ── Seed: Администратор по умолчанию ────────────────────────────────────
    var adminConfig  = app.Configuration.GetSection("DefaultAdmin");
    var adminEmail   = adminConfig["Email"]    ?? "admin@platform.local";
    var adminPass    = adminConfig["Password"] ?? "Admin@123456";
    var adminName    = adminConfig["FullName"] ?? "System Administrator";

    if (await userManager.FindByEmailAsync(adminEmail) is null)
    {
        var admin = new ApplicationUser
        {
            UserName       = adminEmail,
            Email          = adminEmail,
            EmailConfirmed = true,
        };

        var result = await userManager.CreateAsync(admin, adminPass);
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(admin, "Admin");

            var profile = new UsersService.Domain.Entities.UserProfile
            {
                Id             = Guid.NewGuid(),
                IdentityUserId = admin.Id,
                FullName       = adminName,
                RegisteredAt   = DateTime.UtcNow,
                IsBlocked      = false,
            };
            db.UserProfiles.Add(profile);
            await db.SaveChangesAsync();
        }
    }
}

// ── Middleware pipeline ───────────────────────────────────────────────────────
// ПАТТЕРН: Middleware / Chain of Responsibility
app.UseMiddleware<GlobalExceptionMiddleware>();   // Централизованная обработка ошибок

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
