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
    //  ПАТТЕРН: Repository / Service Layer
    //  Вся бизнес-логика сосредоточена здесь, контроллер остаётся тонким.
    //
    //  ПАТТЕРН: Chain of Responsibility (Authorization Guard)
    //  Проверки прав выстраиваются в цепочку: роль → владелец → ограничения.
    // ──────────────────────────────────────────────────────────────────────────

    public class UserService : IUserService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly AppDbContext _db;

        public UserService(UserManager<ApplicationUser> userManager, AppDbContext db)
        {
            _userManager = userManager;
            _db          = db;
        }

        // ── GET ──────────────────────────────────────────────────────────────

        public async Task<UserDto> GetByIdAsync(string userId, CancellationToken ct = default)
        {
            var user = await _userManager.FindByIdAsync(userId)
                       ?? throw new NotFoundException("Пользователь не найден");
            return await BuildUserDtoAsync(user, ct);
        }

        public async Task<UserDto> GetCurrentAsync(string identityUserId, CancellationToken ct = default)
            => await GetByIdAsync(identityUserId, ct);

        public async Task<IEnumerable<UserDto>> GetAllAsync(CancellationToken ct = default)
        {
            var users = await _userManager.Users.ToListAsync(ct);
            return await BuildManyAsync(users, ct);
        }

        public async Task<IEnumerable<UserDto>> GetAllExceptAdminsAndModeratorsAsync(CancellationToken ct = default)
        {
            var allUsers = await _userManager.Users.ToListAsync(ct);
            var result   = new List<UserDto>();

            foreach (var u in allUsers)
            {
                var roles = await _userManager.GetRolesAsync(u);
                if (!roles.Contains(UserRoles.Admin) && !roles.Contains(UserRoles.Moderator))
                    result.Add(await BuildUserDtoAsync(u, ct, roles));
            }
            return result;
        }

        // ── CREATE ───────────────────────────────────────────────────────────

        public async Task<UserDto> CreateUserAsync(string executorId, CreateUserRequest request, CancellationToken ct = default)
        {
            var executor      = await _userManager.FindByIdAsync(executorId)
                                ?? throw new NotFoundException("Исполнитель не найден");
            var executorRoles = await _userManager.GetRolesAsync(executor);

            // Только Admin может создавать аккаунты
            if (!executorRoles.Contains(UserRoles.Admin))
                throw new ForbiddenException("Недостаточно прав для создания аккаунта");

            var allowedRoles = UserRoles.All;
            if (!allowedRoles.Contains(request.Role))
                throw new DomainException($"Неизвестная роль: {request.Role}");

            var user = new ApplicationUser { UserName = request.Email, Email = request.Email };
            var result = await _userManager.CreateAsync(user, request.Password);
            if (!result.Succeeded)
                throw new DomainException(string.Join("; ", result.Errors.Select(e => e.Description)));

            await _userManager.AddToRoleAsync(user, request.Role);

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

        // ── UPDATE ───────────────────────────────────────────────────────────

        public async Task<UserDto> UpdateProfileAsync(string userId, UpdateProfileRequest request, CancellationToken ct = default)
        {
            var user = await _userManager.FindByIdAsync(userId)
                       ?? throw new NotFoundException("Пользователь не найден");

            var profile = await _db.UserProfiles
                              .FirstOrDefaultAsync(p => p.IdentityUserId == userId, ct)
                          ?? throw new NotFoundException("Профиль не найден");

            if (request.FullName  is not null) profile.FullName  = request.FullName;
            if (request.Bio       is not null) profile.Bio       = request.Bio;
            if (request.AvatarUrl is not null) profile.AvatarUrl = request.AvatarUrl;

            await _db.SaveChangesAsync(ct);
            return await BuildUserDtoAsync(user, ct);
        }

        public async Task ChangePasswordAsync(string userId, ChangePasswordRequest request, CancellationToken ct = default)
        {
            var user = await _userManager.FindByIdAsync(userId)
                       ?? throw new NotFoundException("Пользователь не найден");

            var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
            if (!result.Succeeded)
                throw new DomainException(string.Join("; ", result.Errors.Select(e => e.Description)));
        }

        // ── DELETE ───────────────────────────────────────────────────────────

        public async Task DeleteAccountAsync(string executorId, string targetUserId, CancellationToken ct = default)
        {
            var executor      = await _userManager.FindByIdAsync(executorId)
                                ?? throw new NotFoundException("Исполнитель не найден");
            var target        = await _userManager.FindByIdAsync(targetUserId)
                                ?? throw new NotFoundException("Пользователь не найден");

            var executorRoles = await _userManager.GetRolesAsync(executor);
            var targetRoles   = await _userManager.GetRolesAsync(target);

            // ── Chain of Responsibility: проверка прав на удаление ──
            if (executorId == targetUserId)
            {
                // Любой может удалить свой аккаунт (кроме Admin — защита)
                if (targetRoles.Contains(UserRoles.Admin))
                    throw new ForbiddenException("Администратор не может удалить собственный аккаунт");
            }
            else if (executorRoles.Contains(UserRoles.Admin))
            {
                // Admin может удалить любого
            }
            else if (executorRoles.Contains(UserRoles.Moderator))
            {
                // Moderator — только Teacher и User
                if (targetRoles.Contains(UserRoles.Admin) || targetRoles.Contains(UserRoles.Moderator))
                    throw new ForbiddenException("Модератор не может удалить администратора или другого модератора");
            }
            else
            {
                throw new ForbiddenException("Недостаточно прав для удаления");
            }

            // Удаляем профиль и группы
            var profile = await _db.UserProfiles
                .FirstOrDefaultAsync(p => p.IdentityUserId == targetUserId, ct);
            if (profile is not null) _db.UserProfiles.Remove(profile);

            var memberships = await _db.GroupMembers
                .Where(m => m.IdentityUserId == targetUserId).ToListAsync(ct);
            _db.GroupMembers.RemoveRange(memberships);

            await _db.SaveChangesAsync(ct);
            await _userManager.DeleteAsync(target);
        }

        // ── ROLE / BLOCK ─────────────────────────────────────────────────────

        public async Task ChangeRoleAsync(string executorId, string targetUserId, ChangeRoleRequest request, CancellationToken ct = default)
        {
            var executor      = await _userManager.FindByIdAsync(executorId)
                                ?? throw new NotFoundException("Исполнитель не найден");
            var executorRoles = await _userManager.GetRolesAsync(executor);

            if (!executorRoles.Contains(UserRoles.Admin))
                throw new ForbiddenException("Только администратор может изменять роли");

            if (!UserRoles.All.Contains(request.NewRole))
                throw new DomainException($"Неизвестная роль: {request.NewRole}");

            var target = await _userManager.FindByIdAsync(targetUserId)
                         ?? throw new NotFoundException("Пользователь не найден");

            var currentRoles = await _userManager.GetRolesAsync(target);
            await _userManager.RemoveFromRolesAsync(target, currentRoles);
            await _userManager.AddToRoleAsync(target, request.NewRole);
        }

        public async Task SetBlockAsync(string executorId, string targetUserId, BlockRequest request, CancellationToken ct = default)
        {
            var executor      = await _userManager.FindByIdAsync(executorId)
                                ?? throw new NotFoundException("Исполнитель не найден");
            var executorRoles = await _userManager.GetRolesAsync(executor);

            var target      = await _userManager.FindByIdAsync(targetUserId)
                              ?? throw new NotFoundException("Пользователь не найден");
            var targetRoles = await _userManager.GetRolesAsync(target);

            if (executorRoles.Contains(UserRoles.Admin))
            {
                // Admin блокирует любого
            }
            else if (executorRoles.Contains(UserRoles.Moderator))
            {
                // Moderator — только Teacher и User
                if (targetRoles.Contains(UserRoles.Admin) || targetRoles.Contains(UserRoles.Moderator))
                    throw new ForbiddenException("Модератор не может блокировать администратора или другого модератора");
            }
            else
            {
                throw new ForbiddenException("Недостаточно прав для блокировки");
            }

            var profile = await _db.UserProfiles
                              .FirstOrDefaultAsync(p => p.IdentityUserId == targetUserId, ct)
                          ?? throw new NotFoundException("Профиль не найден");

            profile.IsBlocked = request.IsBlocked;
            await _db.SaveChangesAsync(ct);
        }

        // ── Private Helpers ──────────────────────────────────────────────────

        private async Task<IEnumerable<UserDto>> BuildManyAsync(
            IEnumerable<ApplicationUser> users, CancellationToken ct)
        {
            var result = new List<UserDto>();
            foreach (var u in users)
                result.Add(await BuildUserDtoAsync(u, ct));
            return result;
        }

        private async Task<UserDto> BuildUserDtoAsync(
            ApplicationUser user, CancellationToken ct,
            IList<string>? preloadedRoles = null)
        {
            var roles   = preloadedRoles ?? await _userManager.GetRolesAsync(user);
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
