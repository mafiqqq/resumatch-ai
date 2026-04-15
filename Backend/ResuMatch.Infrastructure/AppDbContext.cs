using Microsoft.EntityFrameworkCore;
using ResuMatch.Domain;

using ResuMatch.Application;

namespace ResuMatch.Infrastructure
{
    public class AppDbContext : DbContext, IAppDbContext
    {
        public DbSet<User> Users { get; set; }
        public DbSet<UserProfile> Profiles { get; set; }
        public DbSet<JobApplication> Applications { get; set; }

        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options) { }
    }
}
