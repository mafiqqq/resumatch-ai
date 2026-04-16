using Microsoft.EntityFrameworkCore;
using ResuMatch.Domain;
using ResuMatch.Application;

namespace ResuMatch.Infrastructure
{
    public class AppDbContext : DbContext, IAppDbContext
    {
        public DbSet<User> Users { get; set; }
        public DbSet<UserProfile> Profiles { get; set; }
        public DbSet<WorkExperience> WorkExperiences { get; set; }
        public DbSet<Education> Educations { get; set; }
        public DbSet<JobApplication> Applications { get; set; }

        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ── User ──────────────────────────────────────────────────────────
            modelBuilder.Entity<User>()
                .HasOne(u => u.Profile)
                .WithOne(p => p.User)
                .HasForeignKey<UserProfile>(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // ── UserProfile ───────────────────────────────────────────────────
            // Unique index: one profile per user
            modelBuilder.Entity<UserProfile>()
                .HasIndex(p => p.UserId)
                .IsUnique();

            // Note: Npgsql automatically maps List<string> → text[] with no extra config needed.

            // ── WorkExperience ────────────────────────────────────────────────
            modelBuilder.Entity<WorkExperience>()
                .HasOne(w => w.UserProfile)
                .WithMany(p => p.WorkExperiences)
                .HasForeignKey(w => w.UserProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            // ── Education ─────────────────────────────────────────────────────
            modelBuilder.Entity<Education>()
                .HasOne(e => e.UserProfile)
                .WithMany(p => p.Educations)
                .HasForeignKey(e => e.UserProfileId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
