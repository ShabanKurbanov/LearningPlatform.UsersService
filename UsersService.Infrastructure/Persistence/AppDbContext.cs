using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using UsersService.Domain.Entities;
using UsersService.Infrastructure.Identity;

namespace UsersService.Infrastructure.Persistence
{
    public class AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole, string>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
        public DbSet<Group>       Groups       => Set<Group>();
        public DbSet<GroupMember> GroupMembers => Set<GroupMember>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Переименование таблиц Identity
            builder.Entity<ApplicationUser>()        .ToTable("Users");
            builder.Entity<IdentityRole>()           .ToTable("Roles");
            builder.Entity<IdentityUserRole<string>>().ToTable("UserRoles");
            builder.Entity<IdentityUserClaim<string>>().ToTable("UserClaims");
            builder.Entity<IdentityUserLogin<string>>().ToTable("UserLogins");
            builder.Entity<IdentityRoleClaim<string>>().ToTable("RoleClaims");
            builder.Entity<IdentityUserToken<string>>().ToTable("UserTokens");

            // UserProfile
            builder.Entity<UserProfile>(b =>
            {
                b.ToTable("UserProfiles");
                b.HasKey(x => x.Id);
                b.Property(x => x.FullName).HasMaxLength(200);
                b.HasIndex(x => x.IdentityUserId).IsUnique();
            });

            // Group
            builder.Entity<Group>(b =>
            {
                b.ToTable("Groups");
                b.HasKey(x => x.Id);
                b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            });

            // GroupMember
            builder.Entity<GroupMember>(b =>
            {
                b.ToTable("GroupMembers");
                b.HasKey(x => x.Id);
                b.HasIndex(x => new { x.GroupId, x.IdentityUserId }).IsUnique();
                b.HasOne(x => x.Group)
                 .WithMany(g => g.Members)
                 .HasForeignKey(x => x.GroupId)
                 .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
