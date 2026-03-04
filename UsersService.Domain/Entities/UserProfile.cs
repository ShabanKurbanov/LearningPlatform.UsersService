namespace UsersService.Domain.Entities
{
    /// <summary>
    /// Доменная сущность профиля пользователя (доп. данные сверх Identity).
    /// </summary>
    public class UserProfile
    {
        public Guid   Id               { get; set; }
        public string IdentityUserId   { get; set; } = default!;
        public string? FullName        { get; set; }
        public string? Bio             { get; set; }
        public string? AvatarUrl       { get; set; }
        public DateTime RegisteredAt   { get; set; }
        public bool   IsBlocked        { get; set; }
    }
}
