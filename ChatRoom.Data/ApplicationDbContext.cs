using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace ChatRoom.Data
{
    public class ApplicationDbContext : IdentityDbContext<ChatUser>
    {
        private readonly bool seedDb;

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, bool seedDb = true)
            : base(options)
        {
            this.seedDb = seedDb;
        }

        public bool SeedDb => this.seedDb;

        public DbSet<ChatRoom> ChatRooms { get; set; } = null!;

        public DbSet<Message> Messages { get; set; } = null!;

        public DbSet<ChatRoomUser> ChatRoomsUsers { get; set; } = null!;

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            // EF Core caches one model per context type. Without this, the first context
            // built in a process decides whether every later context is seeded or not.
            optionsBuilder.ReplaceService<IModelCacheKeyFactory, SeedAwareModelCacheKeyFactory>();
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ChatRoomUser>()
                .HasKey(cu => new { cu.ChatRoomId, cu.ChatUserId });

            builder.Entity<ChatRoomUser>()
                .HasOne(cu => cu.ChatRoom)
                .WithMany(r => r.Members)
                .HasForeignKey(cu => cu.ChatRoomId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ChatRoomUser>()
                .HasOne(cu => cu.ChatUser)
                .WithMany(u => u.IsMemberOf)
                .HasForeignKey(cu => cu.ChatUserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder
                .Entity<ChatRoom>()
                .HasOne(r => r.Owner)
                .WithMany(u => u.IsOwnerOf)
                .HasForeignKey(t => t.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder
                .Entity<Message>()
                .HasOne(t => t.ChatRoom)
                .WithMany(b => b.Messages)
                .HasForeignKey(t => t.ChatRoomId)
                .OnDelete(DeleteBehavior.Cascade);

            builder
                .Entity<Message>()
                .HasOne(m => m.Owner)
                .WithMany(u => u.Messages)
                .HasForeignKey(m => m.OwnerId)
                .OnDelete(DeleteBehavior.Cascade);

            if (this.seedDb)
            {
                ChatRoomSeed.SeedDatabase(builder);
            }
        }
    }
}
