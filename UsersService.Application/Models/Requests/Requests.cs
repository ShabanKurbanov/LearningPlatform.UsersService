namespace UsersService.Application.Models.Requests
{
    public class LoginRequest
    {
        public string Email    { get; set; } = default!;
        public string Password { get; set; } = default!;
    }

    public class RegisterUserRequest
    {
        public string  Email    { get; set; } = default!;
        public string  Password { get; set; } = default!;
        public string? FullName { get; set; }
    }

    public class CreateUserRequest
    {
        public string  Email    { get; set; } = default!;
        public string  Password { get; set; } = default!;
        public string? FullName { get; set; }
        /// <summary>Роль для нового пользователя. По умолчанию — User.</summary>
        public string  Role     { get; set; } = "User";
    }

    public class ChangePasswordRequest
    {
        public string CurrentPassword { get; set; } = default!;
        public string NewPassword     { get; set; } = default!;
    }

    public class UpdateProfileRequest
    {
        public string? FullName  { get; set; }
        public string? Bio       { get; set; }
        public string? AvatarUrl { get; set; }
    }

    public class ChangeRoleRequest
    {
        public string NewRole { get; set; } = default!;
    }

    public class BlockRequest
    {
        public bool IsBlocked { get; set; }
    }

    public class CreateGroupRequest
    {
        public string  Name        { get; set; } = default!;
        public string? Description { get; set; }
    }

    public class AddGroupMemberRequest
    {
        public string UserId { get; set; } = default!;
    }
}
