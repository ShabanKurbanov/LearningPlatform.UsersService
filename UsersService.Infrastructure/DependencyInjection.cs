using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UsersService.Application.Interfaces;
using UsersService.Infrastructure.Identity;
using UsersService.Infrastructure.Persistence;
using UsersService.Infrastructure.Services;

namespace UsersService.Infrastructure
{
    // ──────────────────────────────────────────────────────────────────────────
    //  ПАТТЕРН: Dependency Injection / Composition Root
    //  Все зависимости регистрируются в одном месте.
    // ──────────────────────────────────────────────────────────────────────────

    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            // EF Core + PostgreSQL
            services.AddDbContext<AppDbContext>(opts =>
                opts.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

            // ASP.NET Core Identity
            services.AddIdentity<ApplicationUser, IdentityRole>(opts =>
            {
                opts.User.RequireUniqueEmail         = true;
                opts.Password.RequiredLength         = 6;
                opts.Password.RequireNonAlphanumeric = false;
                opts.Password.RequireUppercase       = false;
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

            // JWT options
            services.Configure<JwtOptions>(configuration.GetSection("Jwt"));

            // ── Регистрация сервисов (Strategy, Facade, Service Layer) ──
            services.AddScoped<ITokenService, JwtTokenService>();
            services.AddScoped<IAuthService,  AuthService>();
            services.AddScoped<IUserService,  UserService>();
            services.AddScoped<IGroupService, GroupService>();

            return services;
        }
    }
}
