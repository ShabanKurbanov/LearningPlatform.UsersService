namespace UsersService.Domain.Enums
{
    public static class UserRoles
    {
        public const string Admin      = "Admin";
        public const string Moderator  = "Moderator";
        public const string Teacher    = "Teacher";
        public const string User       = "User";

        public static readonly string[] All = { Admin, Moderator, Teacher, User };
    }
}
