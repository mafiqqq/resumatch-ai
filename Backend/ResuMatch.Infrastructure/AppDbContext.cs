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
        public DbSet<UserUsage> UserUsages { get; set; }

        private readonly Microsoft.Extensions.Configuration.IConfiguration _config;

        public AppDbContext(DbContextOptions<AppDbContext> options, Microsoft.Extensions.Configuration.IConfiguration config)
            : base(options)
        {
            _config = config;
        }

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

            // Set up column-level encryption for the Phone number
            var encryptionKey = _config["Encryption:Key"];
            if (!string.IsNullOrEmpty(encryptionKey))
            {
                var phoneConverter = new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<string, string>(
                    v => AesEncryptionHelper.Encrypt(v, encryptionKey),
                    v => AesEncryptionHelper.Decrypt(v, encryptionKey)
                );

                modelBuilder.Entity<UserProfile>()
                    .Property(p => p.Phone)
                    .HasConversion(phoneConverter);
            }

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

            // ── UserUsage ─────────────────────────────────────────────────────
            modelBuilder.Entity<UserUsage>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => new { e.UserId, e.Date }).IsUnique();
                entity.Property(e => e.Date).HasColumnType("date");

                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
