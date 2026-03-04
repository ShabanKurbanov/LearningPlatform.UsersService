using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using UsersService.Application.Interfaces;
using UsersService.Application.Models.Requests;
using UsersService.Application.Models.Responses;
using UsersService.Domain.Entities;
using UsersService.Domain.Enums;
using UsersService.Domain.Exceptions;
using UsersService.Infrastructure.Identity;
using UsersService.Infrastructure.Persistence;

namespace UsersService.Infrastructure.Services
{
    // ──────────────────────────────────────────────────────────────────────────
    //  ПАТТЕРН: Facade
    //  AuthService инкапсулирует сложность Identity (UserManager, SignInManager)
    //  и предоставляет простой интерфейс для контроллера.
    // ──────────────────────────────────────────────────────────────────────────

    public class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ITokenService _tokenService;
        private readonly AppDbContext _db;

        public AuthService(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ITokenService tokenService,
            AppDbContext db)
        {
            _userManager   = userManager;
            _signInManager = signInManager;
            _tokenService  = tokenService;
            _db            = db;
        }

        public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
        {
            var user = await _userManager.Users
                .FirstOrDefaultAsync(u => u.Email == request.Email, ct)
                ?? throw new DomainException("Неверный email или пароль");

            var profile = await _db.UserProfiles
                .FirstOrDefaultAsync(p => p.IdentityUserId == user.Id, ct);

            if (profile?.IsBlocked == true)
                throw new ForbiddenException("Аккаунт заблокирован");

            var check = await _signInManager.CheckPasswordSignInAsync(user, request.Password, false);
            if (!check.Succeeded)
                throw new DomainException("Неверный email или пароль");

            var token = await _tokenService.GenerateTokenAsync(user.Id, ct);
            return new AuthResponse { Token = token };
        }

        public async Task<UserDto> RegisterAsync(RegisterUserRequest request, CancellationToken ct = default)
        {
            var user = new ApplicationUser
            {
                UserName = request.Email,
                Email    = request.Email,
            };

            var result = await _userManager.CreateAsync(user, request.Password);
            if (!result.Succeeded)
                throw new DomainException(string.Join("; ", result.Errors.Select(e => e.Description)));

            await _userManager.AddToRoleAsync(user, UserRoles.User);

            var profile = new UserProfile
            {
                Id             = Guid.NewGuid(),
                IdentityUserId = user.Id,
                FullName       = request.FullName,
                RegisteredAt   = DateTime.UtcNow,
                IsBlocked      = false,
            };

            _db.UserProfiles.Add(profile);
            await _db.SaveChangesAsync(ct);

            return await BuildUserDtoAsync(user, ct);
        }

        // ── Helpers ─────────────────────────────────────────────────────────
        private async Task<UserDto> BuildUserDtoAsync(ApplicationUser user, CancellationToken ct)
        {
            var roles   = await _userManager.GetRolesAsync(user);
            var profile = await _db.UserProfiles
                .FirstOrDefaultAsync(p => p.IdentityUserId == user.Id, ct);

            return new UserDto
            {
                Id           = user.Id,
                Email        = user.Email!,
                FullName     = profile?.FullName,
                Bio          = profile?.Bio,
                AvatarUrl    = profile?.AvatarUrl,
                IsBlocked    = profile?.IsBlocked ?? false,
                RegisteredAt = profile?.RegisteredAt ?? DateTime.MinValue,
                Roles        = roles,
            };
        }
    }
}
