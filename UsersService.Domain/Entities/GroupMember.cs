namespace UsersService.Domain.Entities
{
    /// <summary>
    /// Связь «пользователь ↔ группа».
    /// </summary>
    public class GroupMember
    {
        public Guid   Id             { get; set; }
        public Guid   GroupId        { get; set; }
        public string IdentityUserId { get; set; } = default!;
        public DateTime JoinedAt     { get; set; }

        // Navigation
        public Group  Group { get; set; } = default!;
    }
}
