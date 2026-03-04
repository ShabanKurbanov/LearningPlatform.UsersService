using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using UsersService.Application.Interfaces;
using UsersService.Application.Models.Requests;

namespace UsersService.Api.Controllers
{
    /// <summary>
    /// Управление пользователями.
    /// Права доступа описаны в XML-комментариях каждого метода.
    /// </summary>
    [ApiController]
    [Route("api/users")]
    [Authorize]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;

        public UsersController(IUserService userService) => _userService = userService;

        private string CurrentUserId =>
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Нет ID в токене");

        // ── LIST ─────────────────────────────────────────────────────────────

        /// <summary>
        /// [Admin] — список всех пользователей.
        /// </summary>
        [HttpGet]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> GetAll(CancellationToken ct)
            => Ok(await _userService.GetAllAsync(ct));

        /// <summary>
        /// [Moderator] — список пользователей (без Admin и Moderator).
        /// </summary>
        [HttpGet("limited")]
        [Authorize(Policy = "ModeratorOrAbove")]
        public async Task<IActionResult> GetLimited(CancellationToken ct)
            => Ok(await _userService.GetAllExceptAdminsAndModeratorsAsync(ct));

        // ── GET BY ID ────────────────────────────────────────────────────────

        /// <summary>[Admin, Moderator] — профиль любого пользователя.</summary>
        [HttpGet("{userId}")]
        [Authorize(Policy = "ModeratorOrAbove")]
        public async Task<IActionResult> GetById(string userId, CancellationToken ct)
            => Ok(await _userService.GetByIdAsync(userId, ct));

        // ── CREATE ───────────────────────────────────────────────────────────

        /// <summary>[Admin] — создать аккаунт с любой ролью.</summary>
        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Create(
            [FromBody] CreateUserRequest request, CancellationToken ct)
        {
            var user = await _userService.CreateUserAsync(CurrentUserId, request, ct);
            return CreatedAtAction(nameof(GetById), new { userId = user.Id }, user);
        }

        // ── PROFILE UPDATE ───────────────────────────────────────────────────

        /// <summary>
        /// Изменить профиль.
        /// Каждый может изменить только свой профиль (проверка в сервисе при необходимости).
        /// </summary>
        [HttpPut("{userId}/profile")]
        public async Task<IActionResult> UpdateProfile(
            string userId, [FromBody] UpdateProfileRequest request, CancellationToken ct)
        {
            // Только владелец или Admin
            if (userId != CurrentUserId && !User.IsInRole("Admin"))
                return Forbid();

            return Ok(await _userService.UpdateProfileAsync(userId, request, ct));
        }

        // ── CHANGE PASSWORD ──────────────────────────────────────────────────

        /// <summary>Изменить пароль (только свой).</summary>
        [HttpPut("{userId}/password")]
        public async Task<IActionResult> ChangePassword(
            string userId, [FromBody] ChangePasswordRequest request, CancellationToken ct)
        {
            if (userId != CurrentUserId)
                return Forbid();

            await _userService.ChangePasswordAsync(userId, request, ct);
            return NoContent();
        }

        // ── DELETE ───────────────────────────────────────────────────────────

        /// <summary>
        /// Удалить аккаунт.
        /// Admin — любой. Moderator — Teacher/User. Остальные — только свой.
        /// </summary>
        [HttpDelete("{userId}")]
        public async Task<IActionResult> Delete(string userId, CancellationToken ct)
        {
            await _userService.DeleteAccountAsync(CurrentUserId, userId, ct);
            return NoContent();
        }

        // ── ROLE ─────────────────────────────────────────────────────────────

        /// <summary>[Admin] — изменить роль пользователя.</summary>
        [HttpPut("{userId}/role")]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> ChangeRole(
            string userId, [FromBody] ChangeRoleRequest request, CancellationToken ct)
        {
            await _userService.ChangeRoleAsync(CurrentUserId, userId, request, ct);
            return NoContent();
        }

        // ── BLOCK ────────────────────────────────────────────────────────────

        /// <summary>
        /// [Admin, Moderator] — заблокировать/разблокировать.
        /// Moderator не может трогать Admin и Moderator.
        /// </summary>
        [HttpPut("{userId}/block")]
        [Authorize(Policy = "ModeratorOrAbove")]
        public async Task<IActionResult> SetBlock(
            string userId, [FromBody] BlockRequest request, CancellationToken ct)
        {
            await _userService.SetBlockAsync(CurrentUserId, userId, request, ct);
            return NoContent();
        }
    }
}
