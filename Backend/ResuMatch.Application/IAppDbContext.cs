using Microsoft.EntityFrameworkCore;
using ResuMatch.Domain;
using System.Threading;
using System.Threading.Tasks;

namespace ResuMatch.Application
{
    public interface IAppDbContext
    {
        DbSet<User> Users { get; set; }
        DbSet<UserProfile> Profiles { get; set; }
        DbSet<WorkExperience> WorkExperiences { get; set; }
        DbSet<Education> Educations { get; set; }
        DbSet<JobApplication> Applications { get; set; }
        DbSet<UserUsage> UserUsages { get; set; }
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
