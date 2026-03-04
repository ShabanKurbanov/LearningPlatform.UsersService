using Microsoft.AspNetCore.Identity;

namespace UsersService.Infrastructure.Identity
{
    /// <summary>
    /// Расширение IdentityUser для нашего сервиса.
    /// </summary>
    public class ApplicationUser : IdentityUser
    {
        // Дополнительные поля можно добавить здесь.
        // Профиль хранится в отдельной таблице UserProfiles (UserProfile entity).
    }
}
