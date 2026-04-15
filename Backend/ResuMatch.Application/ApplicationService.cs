using System;
using System.Threading.Tasks;
using ResuMatch.Domain;

namespace ResuMatch.Application
{
    public class ApplicationService
    {
        private readonly ResumeAgent _resume;
        private readonly CoverLetterAgent _cover;
        private readonly IAppDbContext _db;

        public ApplicationService(ResumeAgent r, CoverLetterAgent c, IAppDbContext db)
        {
            _resume = r;
            _cover = c;
            _db = db;
        }

        public async Task<JobApplication> Run(Guid userId, string profile, string jd)
        {
            var tailored = await _resume.Run(profile, jd);
            var cover = await _cover.Run(tailored, jd);

            var app = new JobApplication
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                JobDescription = jd,
                TailoredResumeJson = tailored,
                CoverLetter = cover,
                CreatedAt = DateTime.UtcNow
            };

            _db.Applications.Add(app);
            await _db.SaveChangesAsync();

            return app;
        }
    }
}
