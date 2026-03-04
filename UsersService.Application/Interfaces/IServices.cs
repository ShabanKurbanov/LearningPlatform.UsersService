using UsersService.Application.Models.Requests;
using UsersService.Application.Models.Responses;

namespace UsersService.Application.Interfaces
{
    // ──────────────────────────────────────────────────────────
    //  ПАТТЕРН: Interface Segregation (ISP) из SOLID
    //  Интерфейсы разделены по зонам ответственности.
    // ──────────────────────────────────────────────────────────

    /// <summary>Аутентификация и саморегистрация.</summary>
    public interface IAuthService
    {
        Task<AuthResponse>  LoginAsync(LoginRequest request, CancellationToken ct = default);
        Task<UserDto>       RegisterAsync(RegisterUserRequest request, CancellationToken ct = default);
    }

    /// <summary>
    /// Операции над пользователями.
    /// ПАТТЕРН: Repository / Service Layer — бизнес-логика отделена от контроллера.
    /// </summary>
    public interface IUserService
    {
        // ── Общие ──────────────────────────────────────────────
        Task<UserDto>   GetByIdAsync(string userId, CancellationToken ct = default);
        Task<UserDto>   GetCurrentAsync(string identityUserId, CancellationToken ct = default);

        // ── Управление профилем (любой пользователь — своим) ──
        Task<UserDto>   UpdateProfileAsync(string userId, UpdateProfileRequest request, CancellationToken ct = default);
        Task            ChangePasswordAsync(string userId, ChangePasswordRequest request, CancellationToken ct = default);
        Task            DeleteAccountAsync(string executorId, string targetUserId, CancellationToken ct = default);

        // ── Административные операции ──────────────────────────
        Task<IEnumerable<UserDto>> GetAllAsync(CancellationToken ct = default);
        Task<IEnumerable<UserDto>> GetAllExceptAdminsAndModeratorsAsync(CancellationToken ct = default);
        Task<UserDto>   CreateUserAsync(string executorId, CreateUserRequest request, CancellationToken ct = default);
        Task            ChangeRoleAsync(string executorId, string targetUserId, ChangeRoleRequest request, CancellationToken ct = default);
        Task            SetBlockAsync(string executorId, string targetUserId, BlockRequest request, CancellationToken ct = default);
    }

    /// <summary>Управление учебными группами.</summary>
    public interface IGroupService
    {
        Task<IEnumerable<GroupDto>>  GetAllGroupsAsync(CancellationToken ct = default);
        Task<GroupDetailsDto>        GetGroupAsync(Guid groupId, CancellationToken ct = default);
        Task<IEnumerable<UserDto>>   GetGroupUsersAsync(Guid groupId, string teacherIdentityId, CancellationToken ct = default);
        Task<GroupDto>               CreateGroupAsync(string executorId, CreateGroupRequest request, CancellationToken ct = default);
        Task                         DeleteGroupAsync(string executorId, Guid groupId, CancellationToken ct = default);
        Task                         AddMemberAsync(string executorId, Guid groupId, AddGroupMemberRequest request, CancellationToken ct = default);
        Task                         RemoveMemberAsync(string executorId, Guid groupId, string memberId, CancellationToken ct = default);
    }

    /// <summary>Генерация JWT-токена (ПАТТЕРН: Strategy — алгоритм генерации скрыт за интерфейсом).</summary>
    public interface ITokenService
    {
        Task<string> GenerateTokenAsync(string userId, CancellationToken ct = default);
    }
}
