using Microsoft.EntityFrameworkCore;
using SportQuestParty.Models;

namespace SportQuestParty.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<User> Users => Set<User>();
        public DbSet<Avatar> Avatars => Set<Avatar>();
        public DbSet<Room> Rooms => Set<Room>();
        public DbSet<GameMode> GameModes => Set<GameMode>();
        public DbSet<Match> Matches => Set<Match>();
        public DbSet<MatchPlayer> MatchPlayers => Set<MatchPlayer>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ---------- Users
            modelBuilder.Entity<User>(e =>
            {
                e.HasIndex(u => u.Username).IsUnique();
                e.HasIndex(u => u.Email).IsUnique();
                e.Property(u => u.Role).HasConversion<string>().HasMaxLength(10);
            });

            // ---------- Avatars (1 user : 0..1 avatar)
            modelBuilder.Entity<Avatar>(e =>
            {
                e.HasIndex(a => a.UserId).IsUnique();
                e.HasOne(a => a.User)
                 .WithOne(u => u.Avatar)
                 .HasForeignKey<Avatar>(a => a.UserId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            // ---------- Rooms
            modelBuilder.Entity<Room>(e =>
            {
                e.HasIndex(r => r.RoomCode).IsUnique();
                e.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
                e.HasOne(r => r.Host)
                 .WithMany(u => u.HostedRooms)
                 .HasForeignKey(r => r.HostUserId)
                 .OnDelete(DeleteBehavior.Restrict);
                e.HasOne(r => r.GameMode)
                 .WithMany(g => g.Rooms)
                 .HasForeignKey(r => r.GameModeId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // ---------- Matches
            modelBuilder.Entity<Match>(e =>
            {
                e.Property(m => m.Status).HasConversion<string>().HasMaxLength(20);
                e.Property(m => m.WinningTeam).HasConversion<string>().HasMaxLength(10);
                e.HasOne(m => m.Room)
                 .WithMany(r => r.Matches)
                 .HasForeignKey(m => m.RoomId)
                 .OnDelete(DeleteBehavior.SetNull);
                e.HasOne(m => m.GameMode)
                 .WithMany(g => g.Matches)
                 .HasForeignKey(m => m.GameModeId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // ---------- MatchPlayers
            modelBuilder.Entity<MatchPlayer>(e =>
            {
                e.Property(p => p.Team).HasConversion<string>().HasMaxLength(10);
                e.Property(p => p.Result).HasConversion<string>().HasMaxLength(10);
                e.HasOne(p => p.Match)
                 .WithMany(m => m.Players)
                 .HasForeignKey(p => p.MatchId)
                 .OnDelete(DeleteBehavior.Cascade);
                e.HasOne(p => p.User)
                 .WithMany(u => u.MatchPlayers)
                 .HasForeignKey(p => p.UserId)
                 .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
