namespace UsersService.Application.Models.Responses
{
    public class UserDto
    {
        public string  Id        { get; set; } = default!;
        public string  Email     { get; set; } = default!;
        public string? FullName  { get; set; }
        public string? Bio       { get; set; }
        public string? AvatarUrl { get; set; }
        public bool    IsBlocked { get; set; }
        public DateTime RegisteredAt { get; set; }
        public IEnumerable<string> Roles { get; set; } = Array.Empty<string>();
    }

    public class GroupDto
    {
        public Guid    Id          { get; set; }
        public string  Name        { get; set; } = default!;
        public string? Description { get; set; }
        public DateTime CreatedAt  { get; set; }
        public int MembersCount    { get; set; }
    }

    public class GroupDetailsDto : GroupDto
    {
        public IEnumerable<GroupMemberDto> Members { get; set; } = Array.Empty<GroupMemberDto>();
    }

    public class GroupMemberDto
    {
        public string  UserId    { get; set; } = default!;
        public string  Email     { get; set; } = default!;
        public string? FullName  { get; set; }
        public string  Role      { get; set; } = default!;
        public DateTime JoinedAt { get; set; }
    }

    public class AuthResponse
    {
        public string Token { get; set; } = default!;
    }
}
