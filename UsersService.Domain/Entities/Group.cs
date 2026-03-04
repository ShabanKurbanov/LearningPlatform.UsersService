namespace UsersService.Domain.Entities
{
    /// <summary>
    /// Учебная группа. Может содержать преподавателей и студентов (пользователей).
    /// </summary>
    public class Group
    {
        public Guid   Id          { get; set; }
        public string Name        { get; set; } = default!;
        public string? Description { get; set; }
        public DateTime CreatedAt { get; set; }

        // Navigation
        public ICollection<GroupMember> Members { get; set; } = new List<GroupMember>();
    }
}
