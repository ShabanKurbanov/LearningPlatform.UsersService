using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using UsersService.Application.Interfaces;
using UsersService.Infrastructure.Identity;

namespace UsersService.Infrastructure.Services
{
    // ──────────────────────────────────────────────────────────────────────────
    //  ПАТТЕРН: Strategy
    //  ITokenService скрывает алгоритм генерации токена.
    //  При необходимости можно подменить реализацию (например, RSA вместо HMAC).
    // ──────────────────────────────────────────────────────────────────────────

    public class JwtOptions
    {
        public string Secret   { get; set; } = default!;
        public string Issuer   { get; set; } = default!;
        public string Audience { get; set; } = default!;
        public int    ExpiresHours { get; set; } = 3;
    }

    public class JwtTokenService : ITokenService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly JwtOptions _opts;

        public JwtTokenService(UserManager<ApplicationUser> userManager, IOptions<JwtOptions> opts)
        {
            _userManager = userManager;
            _opts        = opts.Value;
        }

        public async Task<string> GenerateTokenAsync(string userId, CancellationToken ct = default)
        {
            var user = await _userManager.FindByIdAsync(userId)
                       ?? throw new InvalidOperationException("User not found");

            var roles = await _userManager.GetRolesAsync(user);

            var key   = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opts.Secret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub,   user.Id),
                new(JwtRegisteredClaimNames.Email, user.Email!),
                new(ClaimTypes.NameIdentifier,     user.Id),
            };

            foreach (var role in roles)
                claims.Add(new Claim(ClaimTypes.Role, role));

            var token = new JwtSecurityToken(
                issuer:             _opts.Issuer,
                audience:           _opts.Audience,
                claims:             claims,
                expires:            DateTime.UtcNow.AddHours(_opts.ExpiresHours),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
