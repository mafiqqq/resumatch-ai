using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ResuMatch.Application.DTOs;
using ResuMatch.Domain;

namespace ResuMatch.Application
{
    /// <summary>
    /// Orchestrates job application CRUD and AI generation workflows.
    /// Creation is fast (DB save + enqueue only); the heavy AI work runs
    /// in the background via <see cref="IApplicationQueue"/>.
    /// </summary>
    public class ApplicationService
    {
        private readonly ResumeAgent _resumeAgent;
        private readonly CoverLetterAgent _coverLetterAgent;
        private readonly IAppDbContext _db;
        private readonly IApplicationQueue _queue;

        /// <summary>Initialises the service with all required dependencies.</summary>
        public ApplicationService(
            ResumeAgent resumeAgent,
            CoverLetterAgent coverLetterAgent,
            IAppDbContext db,
            IApplicationQueue queue)
        {
            _resumeAgent      = resumeAgent;
            _coverLetterAgent = coverLetterAgent;
            _db               = db;
            _queue            = queue;
        }

        // ── TASK 1: Create a job application (Pending, no AI yet) ─────────────

        /// <summary>
        /// Creates a new job application record (Status = Pending), persists it,
        /// then enqueues the ID for background AI processing.
        /// Returns immediately — the HTTP response is sent before any AI work begins.
        /// </summary>
        public async Task<CreateJobApplicationResponse> CreateAsync(Guid userId, CreateJobApplicationRequest request)
        {
            var application = new JobApplication
            {
                Id             = Guid.NewGuid(),
                UserId         = userId,
                JobDescription = request.JobDescription,
                JobTitle       = request.JobTitle,
                CompanyName    = request.CompanyName,
                Status         = JobApplicationStatus.Pending,
                CreatedAt      = DateTime.UtcNow
            };

            _db.Applications.Add(application);
            await _db.SaveChangesAsync();

            // Enqueue AFTER the DB commit so the background service always finds the row.
            await _queue.EnqueueAsync(application.Id);

            return new CreateJobApplicationResponse
            {
                ApplicationId = application.Id,
                Status        = application.Status
            };
        }

        /// <summary>
        /// Returns the current status of an application for the given user.
        /// Returns <c>null</c> if the application does not exist or belongs to another user.
        /// </summary>
        public async Task<ApplicationStatusResponse?> GetStatusAsync(Guid userId, Guid applicationId)
        {
            var application = await _db.Applications
                .FirstOrDefaultAsync(a => a.Id == applicationId && a.UserId == userId);

            if (application is null) return null;

            return new ApplicationStatusResponse
            {
                ApplicationId = application.Id,
                Status        = application.Status
            };
        }

        /// <summary>
        /// Retrieves the full application record for a given user.
        /// Returns null if not found or belongs to another user.
        /// </summary>
        public async Task<JobApplication?> GetApplicationAsync(Guid userId, Guid applicationId)
        {
            return await _db.Applications
                .FirstOrDefaultAsync(a => a.Id == applicationId && a.UserId == userId);
        }

        // ── TASK 2: Run AI generation on an existing application ──────────────

        public async Task<GenerateResponse> GenerateAsync(Guid userId, Guid applicationId)
        {
            // Single query: fetch application and verify ownership in one shot
            var application = await _db.Applications
                .FirstOrDefaultAsync(a => a.Id == applicationId && a.UserId == userId);

            if (application == null)
                throw new KeyNotFoundException($"Application {applicationId} not found.");

            // Fetch the user's profile with all related data (one query with eager loading)
            var profile = await _db.Profiles
                .Include(p => p.WorkExperiences)
                .Include(p => p.Educations)
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (profile == null)
                throw new InvalidOperationException("User profile not found. Please complete your profile before generating.");

            // Convert structured profile into a readable string for the LLM agents
            var profileText = SerializeProfile(profile);

            try
            {
                // Run both agents — resume first, then cover letter uses the tailored resume
                var tailoredResume = await _resumeAgent.Run(profileText, application.JobDescription);
                var coverLetter    = await _coverLetterAgent.Run(tailoredResume, application.JobDescription);

                application.TailoredResumeJson = tailoredResume;
                application.CoverLetter        = coverLetter;
                application.Status             = JobApplicationStatus.Completed;

                await _db.SaveChangesAsync();

                return new GenerateResponse
                {
                    Resume      = tailoredResume,
                    CoverLetter = coverLetter
                };
            }
            catch
            {
                // Persist failure status so the UI can surface it and allow retry
                application.Status = JobApplicationStatus.Failed;
                await _db.SaveChangesAsync();
                throw;
            }
        }

        // ── TASK 3: List all applications for a user (lightweight) ────────────

        public async Task<List<JobApplicationListDto>> ListAsync(Guid userId)
        {
            return await _db.Applications
                .Where(a => a.UserId == userId)
                .OrderByDescending(a => a.CreatedAt)
                .Select(a => new JobApplicationListDto
                {
                    Id          = a.Id,
                    JobTitle    = a.JobTitle,
                    CompanyName = a.CompanyName,
                    Status      = a.Status,
                    CreatedAt   = a.CreatedAt
                })
                .ToListAsync();
        }

        // ── Private: Convert UserProfile entity to a structured LLM prompt string ──

        private static string SerializeProfile(UserProfile profile)
        {
            var sb = new StringBuilder();

            sb.AppendLine("=== CANDIDATE PROFILE ===");
            sb.AppendLine();

            if (!string.IsNullOrWhiteSpace(profile.Summary))
            {
                sb.AppendLine("PROFESSIONAL SUMMARY:");
                sb.AppendLine(profile.Summary);
                sb.AppendLine();
            }

            if (profile.Skills?.Count > 0)
            {
                sb.AppendLine("SKILLS:");
                sb.AppendLine(string.Join(", ", profile.Skills));
                sb.AppendLine();
            }

            if (profile.WorkExperiences?.Count > 0)
            {
                sb.AppendLine("WORK EXPERIENCE:");
                foreach (var w in profile.WorkExperiences)
                {
                    var end = w.IsCurrent
                        ? "Present"
                        : $"{w.EndMonth:D2}/{w.EndYear}";
                    sb.AppendLine($"- {w.JobTitle} at {w.CompanyName} ({w.StartMonth:D2}/{w.StartYear} – {end})");
                    foreach (var bullet in w.BulletPoints)
                        sb.AppendLine($"  • {bullet}");
                }
                sb.AppendLine();
            }

            if (profile.Educations?.Count > 0)
            {
                sb.AppendLine("EDUCATION:");
                foreach (var e in profile.Educations)
                {
                    var end = e.EndMonth.HasValue
                        ? $"{e.EndMonth:D2}/{e.EndYear}"
                        : "Present";
                    sb.AppendLine($"- {e.ProgrammeName}, {e.InstitutionName} ({e.StartMonth:D2}/{e.StartYear} – {end})");
                }
                sb.AppendLine();
            }

            return sb.ToString();
        }
    }
}
