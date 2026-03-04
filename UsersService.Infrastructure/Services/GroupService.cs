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
    public class GroupService : IGroupService
    {
        private readonly AppDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public GroupService(AppDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db          = db;
            _userManager = userManager;
        }

        public async Task<IEnumerable<GroupDto>> GetAllGroupsAsync(CancellationToken ct = default)
        {
            var groups = await _db.Groups
                .Include(g => g.Members)
                .ToListAsync(ct);

            return groups.Select(g => ToDto(g));
        }

        public async Task<GroupDetailsDto> GetGroupAsync(Guid groupId, CancellationToken ct = default)
        {
            var group = await _db.Groups
                .Include(g => g.Members)
                .FirstOrDefaultAsync(g => g.Id == groupId, ct)
                ?? throw new NotFoundException("Группа не найдена");

            var members = new List<GroupMemberDto>();
            foreach (var m in group.Members)
            {
                var user = await _userManager.FindByIdAsync(m.IdentityUserId);
                if (user is null) continue;
                var roles = await _userManager.GetRolesAsync(user);
                var profile = await _db.UserProfiles
                    .FirstOrDefaultAsync(p => p.IdentityUserId == user.Id, ct);

                members.Add(new GroupMemberDto
                {
                    UserId   = user.Id,
                    Email    = user.Email!,
                    FullName = profile?.FullName,
                    Role     = roles.FirstOrDefault() ?? "User",
                    JoinedAt = m.JoinedAt,
                });
            }

            return new GroupDetailsDto
            {
                Id          = group.Id,
                Name        = group.Name,
                Description = group.Description,
                CreatedAt   = group.CreatedAt,
                MembersCount = group.Members.Count,
                Members     = members,
            };
        }

        /// <summary>Преподаватель видит только своих студентов.</summary>
        public async Task<IEnumerable<UserDto>> GetGroupUsersAsync(
            Guid groupId, string teacherIdentityId, CancellationToken ct = default)
        {
            var teacher      = await _userManager.FindByIdAsync(teacherIdentityId)
                               ?? throw new NotFoundException("Преподаватель не найден");
            var teacherRoles = await _userManager.GetRolesAsync(teacher);

            // Проверяем, что преподаватель состоит в этой группе
            bool isTeacherInGroup = await _db.GroupMembers
                .AnyAsync(m => m.GroupId == groupId && m.IdentityUserId == teacherIdentityId, ct);

            if (!teacherRoles.Contains(UserRoles.Admin) &&
                !teacherRoles.Contains(UserRoles.Moderator) &&
                !isTeacherInGroup)
                throw new ForbiddenException("Вы не состоите в этой группе");

            var members = await _db.GroupMembers
                .Where(m => m.GroupId == groupId)
                .ToListAsync(ct);

            var result = new List<UserDto>();
            foreach (var m in members)
            {
                var user = await _userManager.FindByIdAsync(m.IdentityUserId);
                if (user is null) continue;
                var roles = await _userManager.GetRolesAsync(user);
                var profile = await _db.UserProfiles
                    .FirstOrDefaultAsync(p => p.IdentityUserId == user.Id, ct);

                result.Add(new UserDto
                {
                    Id           = user.Id,
                    Email        = user.Email!,
                    FullName     = profile?.FullName,
                    Bio          = profile?.Bio,
                    AvatarUrl    = profile?.AvatarUrl,
                    IsBlocked    = profile?.IsBlocked ?? false,
                    RegisteredAt = profile?.RegisteredAt ?? DateTime.MinValue,
                    Roles        = roles,
                });
            }
            return result;
        }

        public async Task<GroupDto> CreateGroupAsync(string executorId, CreateGroupRequest request, CancellationToken ct = default)
        {
            await RequireRoles(executorId, new[] { UserRoles.Admin }, "создания группы");

            var group = new Group
            {
                Id          = Guid.NewGuid(),
                Name        = request.Name,
                Description = request.Description,
                CreatedAt   = DateTime.UtcNow,
            };

            _db.Groups.Add(group);
            await _db.SaveChangesAsync(ct);

            return ToDto(group);
        }

        public async Task DeleteGroupAsync(string executorId, Guid groupId, CancellationToken ct = default)
        {
            await RequireRoles(executorId, new[] { UserRoles.Admin }, "удаления группы");

            var group = await _db.Groups.FindAsync(new object[] { groupId }, ct)
                        ?? throw new NotFoundException("Группа не найдена");

            _db.Groups.Remove(group);
            await _db.SaveChangesAsync(ct);
        }

        public async Task AddMemberAsync(string executorId, Guid groupId, AddGroupMemberRequest request, CancellationToken ct = default)
        {
            await RequireRoles(executorId,
                new[] { UserRoles.Admin, UserRoles.Moderator }, "добавления в группу");

            var group = await _db.Groups.FindAsync(new object[] { groupId }, ct)
                        ?? throw new NotFoundException("Группа не найдена");

            var target      = await _userManager.FindByIdAsync(request.UserId)
                              ?? throw new NotFoundException("Пользователь не найден");
            var targetRoles = await _userManager.GetRolesAsync(target);

            // Разрешаем только Teacher и User
            if (!targetRoles.Contains(UserRoles.Teacher) && !targetRoles.Contains(UserRoles.User))
                throw new ForbiddenException("В группу можно добавлять только преподавателей и пользователей");

            var exists = await _db.GroupMembers
                .AnyAsync(m => m.GroupId == groupId && m.IdentityUserId == request.UserId, ct);
            if (exists)
                throw new DomainException("Пользователь уже в группе");

            _db.GroupMembers.Add(new GroupMember
            {
                Id             = Guid.NewGuid(),
                GroupId        = groupId,
                IdentityUserId = request.UserId,
                JoinedAt       = DateTime.UtcNow,
            });
            await _db.SaveChangesAsync(ct);
        }

        public async Task RemoveMemberAsync(string executorId, Guid groupId, string memberId, CancellationToken ct = default)
        {
            await RequireRoles(executorId,
                new[] { UserRoles.Admin, UserRoles.Moderator }, "удаления из группы");

            var member = await _db.GroupMembers
                .FirstOrDefaultAsync(m => m.GroupId == groupId && m.IdentityUserId == memberId, ct)
                ?? throw new NotFoundException("Участник группы не найден");

            _db.GroupMembers.Remove(member);
            await _db.SaveChangesAsync(ct);
        }

        // ── Helpers ──────────────────────────────────────────────────────────

        private async Task RequireRoles(string executorId, string[] allowedRoles, string action)
        {
            var executor      = await _userManager.FindByIdAsync(executorId)
                                ?? throw new NotFoundException("Исполнитель не найден");
            var executorRoles = await _userManager.GetRolesAsync(executor);

            if (!allowedRoles.Any(r => executorRoles.Contains(r)))
                throw new ForbiddenException($"Недостаточно прав для {action}");
        }

        private static GroupDto ToDto(Group g) => new()
        {
            Id           = g.Id,
            Name         = g.Name,
            Description  = g.Description,
            CreatedAt    = g.CreatedAt,
            MembersCount = g.Members?.Count ?? 0,
        };
    }
}
