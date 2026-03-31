using Microsoft.EntityFrameworkCore;
using NexAuction.Core.Entites;

namespace NexAuction.Infrastructure.Persistence
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options):base(options)
        {
            
        }
        public DbSet<Users> users { get; set; }
        public DbSet<Role> roles { get; set; }
        public DbSet<UserRoles> usersRoles { get; set; }
        public DbSet<RefreshToken> refreshTokens { get; set; }
        public DbSet<Product> products { get; set; }
        public DbSet<Auctions> auctions { get; set; }
        public DbSet<Categories> categories { get; set; }
        public DbSet<Orders> orders { get; set; }
        public DbSet<OutboxEvents> outboxEvents { get; set; }
        public DbSet<Bids> bids { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder) //yeh btaega ke userrole conjunction table eh userid aur roleid ka 
        {
            // Migration chalane se pehle ye yahan hona chahiye
            modelBuilder.Entity<UserRoles>()
                .HasKey(ur => new { ur.UID, ur.RId });

            base.OnModelCreating(modelBuilder);
        }
    }
}
