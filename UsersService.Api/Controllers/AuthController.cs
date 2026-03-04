using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using UsersService.Application.Interfaces;
using UsersService.Application.Models.Requests;

namespace UsersService.Api.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService) => _authService = authService;

        /// <summary>Публичная регистрация (роль User).</summary>
        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<IActionResult> Register(
            [FromBody] RegisterUserRequest request, CancellationToken ct)
        {
            var user = await _authService.RegisterAsync(request, ct);
            return Ok(user);
        }

        /// <summary>Логин — возвращает JWT.</summary>
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login(
            [FromBody] LoginRequest request, CancellationToken ct)
        {
            var response = await _authService.LoginAsync(request, ct);
            return Ok(response);
        }

        /// <summary>Информация о текущем авторизованном пользователе.</summary>
        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> Me(
            [FromServices] IUserService userService, CancellationToken ct)
        {
            var id = User.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? throw new InvalidOperationException("Нет ID в токене");
            return Ok(await userService.GetCurrentAsync(id, ct));
        }
    }
}
