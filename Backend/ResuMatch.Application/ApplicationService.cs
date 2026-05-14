using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ResuMatch.Application.DTOs;
using ResuMatch.Application.Exceptions;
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
        private readonly ResumeQualityValidator _validator;
        private readonly IAppDbContext _db;
        private readonly IApplicationQueue _queue;
        private readonly ILogger<ApplicationService> _logger;
        private readonly int _dailyLimit;

        public ApplicationService(
            ResumeAgent resumeAgent,
            CoverLetterAgent coverLetterAgent,
            ResumeQualityValidator validator,
            IAppDbContext db,
            IApplicationQueue queue,
            IConfiguration config,
            ILogger<ApplicationService> logger)
        {
            _resumeAgent = resumeAgent;
            _coverLetterAgent = coverLetterAgent;
            _validator = validator;
            _db = db;
            _queue = queue;
            _logger = logger;
            _dailyLimit = config.GetValue<int>("RateLimiting:DailyGenerationLimit", 3);
        }

        // ── TASK 1: Create a job application (Pending, no AI yet) ────────────

        /// <summary>
        /// Creates a new application (Status = Pending), persists it, then enqueues
        /// the ID for background AI processing. Returns immediately.
        /// </summary>
        public async Task<CreateJobApplicationResponse> CreateAsync(Guid userId, CreateJobApplicationRequest request)
        {
            // 1. Check daily limit
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            
            var usage = await _db.UserUsages
                .FirstOrDefaultAsync(u => u.UserId == userId && u.Date == today);

            if (usage != null && usage.GenerationCount >= _dailyLimit)
            {
                throw new DailyLimitExceededException($"Daily limit of {_dailyLimit} applications reached.");
            }

            var application = new JobApplication
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                JobDescription = request.JobDescription,
                JobTitle = request.JobTitle,
                CompanyName = request.CompanyName,
                Status = JobApplicationStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            _db.Applications.Add(application);

            // 2. Increment usage
            if (usage == null)
            {
                usage = new UserUsage
                {
                    UserId = userId,
                    Date = today,
                    GenerationCount = 1
                };
                _db.UserUsages.Add(usage);
            }
            else
            {
                usage.GenerationCount++;
            }

            await _db.SaveChangesAsync();

            // Enqueue AFTER the DB commit so the background service always finds the row.
            await _queue.EnqueueAsync(application.Id);

            _logger.LogInformation(
                "Application {ApplicationId} created for user {UserId} — enqueued for processing.",
                application.Id, userId);

            return new CreateJobApplicationResponse
            {
                ApplicationId = application.Id,
                Status = application.Status
            };
        }

        public async Task<UsageStatusDto> GetTodayUsageAsync(Guid userId)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            var usage = await _db.UserUsages
                .FirstOrDefaultAsync(u => u.UserId == userId && u.Date == today);

            int count = usage?.GenerationCount ?? 0;

            return new UsageStatusDto(
                GenerationCount: count,
                DailyLimit: _dailyLimit,
                Remaining: Math.Max(0, _dailyLimit - count),
                ResetsAtUtcMidnight: true
            );
        }

        // ── TASK 2: AI generation (called by background service via internal overload) ──

        /// <summary>
        /// Public entry point — validates ownership then delegates to the internal pipeline.
        /// Use this for direct calls (e.g. manual retry from a controller).
        /// </summary>
        public async Task<GenerateResponse> GenerateAsync(Guid userId, Guid applicationId)
        {
            var application = await _db.Applications
                .FirstOrDefaultAsync(a => a.Id == applicationId && a.UserId == userId);

            if (application is null)
            {
                _logger.LogWarning(
                    "GenerateAsync: application {ApplicationId} not found for user {UserId}.",
                    applicationId, userId);
                throw new KeyNotFoundException($"Application {applicationId} not found.");
            }

            var profile = await FetchProfileAsync(userId);

            return await RunGenerationPipelineAsync(application, profile);
        }

        /// <summary>
        /// Skips ownership check — the application ID was already validated at enqueue time.
        /// </summary>
        public async Task<GenerateResponse> GenerateForBackgroundAsync(Guid applicationId)
        {
            var application = await _db.Applications
                .FirstOrDefaultAsync(a => a.Id == applicationId);

            if (application is null)
            {
                _logger.LogWarning(
                    "GenerateForBackgroundAsync: application {ApplicationId} not found — skipping.",
                    applicationId);
                throw new KeyNotFoundException($"Application {applicationId} not found.");
            }

            var profile = await FetchProfileAsync(application.UserId);

            return await RunGenerationPipelineAsync(application, profile);
        }

        // ── TASK 3: List all applications for a user (lightweight) ───────────

        public async Task<List<JobApplicationListDto>> ListAsync(Guid userId)
        {
            return await _db.Applications
                .Where(a => a.UserId == userId)
                .OrderByDescending(a => a.CreatedAt)
                .Select(a => new JobApplicationListDto
                {
                    Id = a.Id,
                    JobTitle = a.JobTitle,
                    CompanyName = a.CompanyName,
                    Status = a.Status,
                    CreatedAt = a.CreatedAt
                })
                .ToListAsync();
        }

        /// <summary>
        /// Returns the current status of an application for the given user.
        /// Returns <c>null</c> if not found or belongs to another user.
        /// </summary>
        public async Task<ApplicationStatusResponse?> GetStatusAsync(Guid userId, Guid applicationId)
        {
            var application = await _db.Applications
                .FirstOrDefaultAsync(a => a.Id == applicationId && a.UserId == userId);

            if (application is null) return null;

            return new ApplicationStatusResponse
            {
                ApplicationId = application.Id,
                Status = application.Status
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
        
        /// <summary>
        /// Retrieves the full application details mapped to a DTO.
        /// </summary>
        public async Task<JobApplicationDetailDto?> GetDetailAsync(Guid userId, Guid applicationId)
        {
            var application = await _db.Applications
                .FirstOrDefaultAsync(a => a.Id == applicationId && a.UserId == userId);

            if (application is null) return null;

            return new JobApplicationDetailDto
            {
                Id = application.Id,
                JobTitle = application.JobTitle,
                CompanyName = application.CompanyName,
                JobDescription = application.JobDescription,
                Status = application.Status.ToString(),
                CreatedAt = application.CreatedAt
            };
        }

        // ── Private: core AI pipeline ─────────────────────────────────────────

        /// <summary>
        /// Runs the full two-agent pipeline: ResumeAgent → CoverLetterAgent.
        /// Persists results and status regardless of success or failure.
        /// </summary>
        private async Task<GenerateResponse> RunGenerationPipelineAsync(
            JobApplication application,
            UserProfile profile)
        {
            try
            {
                _logger.LogInformation(
                    "Starting AI generation for application {ApplicationId}.", application.Id);

                // Step 0 — Extract JD keywords for validation (simple extraction — top words from JD, no LLM call)
                // Split jobDescription by whitespace and punctuation, filter to words 4+ chars, 
                // take distinct top 20 as the keyword list for validation purposes only
                var jdKeywords = application.JobDescription
                    .Split(new[] { ' ', '\n', '\r', ',', '.', ';', ':', '(', ')', '-' }, 
                           StringSplitOptions.RemoveEmptyEntries)
                    .Where(w => w.Length >= 4)
                    .Select(w => w.ToLower().Trim())
                    .Distinct()
                    .Take(20)
                    .ToList();

                const int maxRetries = 2;
                string resumeJson = null!;
                ValidationResult validation = null!;
                string bestResumeJson = null!;
                double bestCoverage = -1;

                // Step 1 — Resume agent produces tailored JSON with retry loop
                for (int attempt = 0; attempt <= maxRetries; attempt++)
                {
                    string userPrompt;
                    
                    if (attempt == 0)
                    {
                        userPrompt = PromptBuilder.BuildResumeUserPrompt(
                            profile, application.JobTitle!, application.CompanyName!, application.JobDescription);
                    }
                    else
                    {
                        var feedback = string.Join("\n", validation.Issues.Select(i => $"- {i}"));
                        userPrompt = PromptBuilder.BuildResumeRetryPrompt(
                            profile, application.JobTitle!, application.CompanyName!, 
                            application.JobDescription, resumeJson, feedback);
                            
                        _logger.LogInformation(
                            "Retry attempt {Attempt} for application {ApplicationId}. Issues: {Issues}",
                            attempt, application.Id, feedback);
                    }

                    resumeJson = await _resumeAgent.Run(userPrompt);
                    validation = _validator.Validate(resumeJson, jdKeywords);
                    
                    // Track best attempt by keyword coverage
                    if (validation.KeywordCoveragePercent > bestCoverage)
                    {
                        bestCoverage = validation.KeywordCoveragePercent;
                        bestResumeJson = resumeJson;
                    }
                    
                    if (validation.IsAcceptable) break;
                }

                // Use best attempt regardless of final validation result
                resumeJson = bestResumeJson;

                // Step 2 — Deserialize LLM output and merge with profile contact details
                var resumeData = MergeTailoredResumeData(resumeJson, profile);

                // Step 3 — Cover letter agent uses the tailored resume JSON as context
                var coverLetter = await _coverLetterAgent.Run(resumeJson, application.JobDescription);

                // Step 4 — Persist
                application.TailoredResumeJson = resumeJson;
                application.CoverLetter = coverLetter;
                application.Status = JobApplicationStatus.Completed;
                application.QualityWarning = validation.IsAcceptable ? null : validation.QualityWarning;
                await _db.SaveChangesAsync();

                _logger.LogInformation(
                    "AI generation completed for application {ApplicationId}.", application.Id);

                return new GenerateResponse
                {
                    Resume = resumeJson,
                    CoverLetter = coverLetter
                };
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex,
                    "Failed to deserialize LLM resume output for application {ApplicationId}.",
                    application.Id);

                application.Status = JobApplicationStatus.Failed;
                await _db.SaveChangesAsync(CancellationToken.None);
                throw new InvalidOperationException(
                    "The AI agent returned an invalid JSON response. Please retry.", ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "AI generation failed for application {ApplicationId}.", application.Id);

                application.Status = JobApplicationStatus.Failed;
                await _db.SaveChangesAsync(CancellationToken.None);
                throw;
            }
        }

        /// <summary>
        /// Fetches the user profile with all related data in a single query.
        /// </summary>
        private async Task<UserProfile> FetchProfileAsync(Guid userId)
        {
            var profile = await _db.Profiles
                .Include(p => p.User)
                .Include(p => p.WorkExperiences)
                .Include(p => p.Educations)
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (profile is not null) return profile;

            _logger.LogWarning("Profile not found for user {UserId}.", userId);
            throw new InvalidOperationException(
                "User profile not found. Please complete your profile before generating.");
        }

        // Add these to ApplicationService.cs

        /// <summary>
        /// Retrieves and deserializes the stored resume JSON for file generation.
        /// Called by the background service after GenerateForBackgroundAsync completes.
        /// </summary>
        public async Task<TailoredResumeData> GetTailoredResumeDataAsync(Guid applicationId)
        {
            var application = await _db.Applications
                .FirstOrDefaultAsync(a => a.Id == applicationId);

            if (application?.TailoredResumeJson is null)
                throw new InvalidOperationException(
                    $"No tailored resume JSON found for application {applicationId}.");

            var profile = await FetchProfileAsync(application.UserId);

            return MergeTailoredResumeData(application.TailoredResumeJson, profile);
        }

        /// <summary>
        /// Persists the generated file paths back to the application record.
        /// </summary>
        public async Task PersistFilePathsAsync(Guid applicationId, string resumePath, string coverLetterPath)
        {
            var application = await _db.Applications
                .FirstOrDefaultAsync(a => a.Id == applicationId);

            if (application is null) return;

            application.ResumePath = resumePath;
            application.CoverLetterPath = coverLetterPath;
            await _db.SaveChangesAsync();
        }

        /// <summary>
        /// Deserializes the raw LLM JSON string into <see cref="LlmResumeOutput"/>
        /// then merges with contact details from the user's profile to produce
        /// a <see cref="TailoredResumeData"/> ready for PDF generation.
        /// </summary>
        private static TailoredResumeData MergeTailoredResumeData(string resumeJson, UserProfile profile)
        {
            var llmOutput = JsonSerializer.Deserialize<LlmResumeOutputDto>(resumeJson)
                ?? throw new JsonException("LLM resume output deserialized to null.");

            return new TailoredResumeData
            {
                // Contact details always come from the trusted profile, never the LLM
                FullName = profile.FullName,
                Email = profile.User.Email,
                Phone = profile.Phone,

                // AI-tailored content
                Summary = llmOutput.Summary,
                Skills = llmOutput.Skills,
                Experiences = llmOutput.Experiences.Select(e => new ResumeExperienceEntry
                {
                    JobTitle = e.JobTitle,
                    Company = e.CompanyName,
                    Duration = e.Duration,
                    Bullets = e.Bullets
                }).ToList(),
                Education = llmOutput.Educations.Select(e => new ResumeEducationEntry
                {
                    Degree = e.ProgrammeName,
                    Institution = e.InstitutionName,
                    Year = e.Duration
                }).ToList()
            };
        }
    }
}