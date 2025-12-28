using ChatAppServer.Models;
using Microsoft.EntityFrameworkCore;
using MongoDB.EntityFrameworkCore.Extensions;

namespace ChatAppServer.Data
{
    public class ChatAppDbContext : DbContext
    {
        private readonly DbContextOptions _options;

        public ChatAppDbContext(DbContextOptions options) : base(options)
        {
            _options = options;
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<Chat> Chats { get; set; }
        public DbSet<Group> Groups { get; set; }
        public DbSet<Profile> Profiles { get; set; }
        public DbSet<RefreshToken> RefreshTokens { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();
            modelBuilder.Entity<User>().ToCollection("users");
            modelBuilder.Entity<RefreshToken>().HasIndex(rt => rt.Body);
            modelBuilder.Entity<RefreshToken>().ToCollection("refresh_tokens");
            modelBuilder.Entity<Profile>().ToCollection("profiles");
            modelBuilder.Entity<Message>().ToCollection("messages");
            modelBuilder.Entity<Chat>().ToCollection("chats");
            modelBuilder.Entity<Group>().ToCollection("groups");
        }
    }
}
