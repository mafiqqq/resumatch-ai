using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ResuMatch.Application;
using ResuMatch.Domain;

namespace ResuMatch.Infrastructure
{
    /// <summary>
    /// Long-running <see cref="BackgroundService"/> that consumes application IDs
    /// from <see cref="ApplicationQueue"/> and orchestrates the AI processing pipeline.
    ///
    /// <para>
    /// Uses <see cref="IServiceScopeFactory"/> to resolve scoped services
    /// (e.g. <see cref="IAppDbContext"/>) per job, which is the standard pattern
    /// for hosted services that need EF Core DbContext access.
    /// </para>
    ///
    /// <para>
    /// <b>Current implementation:</b> stubs the AI call with a 2-second delay.
    /// Step 4 will replace this with real QuestPDF / DOCX generation.
    /// </para>
    /// </summary>
    public sealed class ApplicationProcessingService : BackgroundService
    {
        private readonly ApplicationQueue _queue;
        private readonly IStatusNotifier _notifier;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IResumeFileGenerator _resumeGenerator;
        private readonly ICoverLetterFileGenerator _coverLetterGenerator;
        private readonly ILogger<ApplicationProcessingService> _logger;

        /// <summary>Initialises the service with all required dependencies.</summary>
        public ApplicationProcessingService(
            ApplicationQueue queue,
            IStatusNotifier notifier,
            IServiceScopeFactory scopeFactory,
            IResumeFileGenerator resumeGenerator,
            ICoverLetterFileGenerator coverLetterGenerator,
            ILogger<ApplicationProcessingService> logger)
        {
            _queue               = queue;
            _notifier            = notifier;
            _scopeFactory        = scopeFactory;
            _resumeGenerator     = resumeGenerator;
            _coverLetterGenerator = coverLetterGenerator;
            _logger              = logger;
        }

        /// <inheritdoc/>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("ApplicationProcessingService started.");

            // ReadAllAsync yields each item as it arrives, and completes when the
            // channel is closed (i.e. the host calls StopAsync).
            await foreach (var applicationId in _queue.Reader.ReadAllAsync(stoppingToken))
            {
                await ProcessAsync(applicationId, stoppingToken);
            }

            _logger.LogInformation("ApplicationProcessingService stopped.");
        }

        /// <summary>
        /// Processes a single application: sets status to Processing, runs the
        /// AI stub, then transitions to Completed or Failed and notifies SSE clients.
        /// </summary>
        private async Task ProcessAsync(Guid applicationId, CancellationToken ct)
        {
            _logger.LogInformation("Processing application {ApplicationId}.", applicationId);

            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();

            var application = await db.Applications
                .FirstOrDefaultAsync(a => a.Id == applicationId, ct);

            if (application is null)
            {
                _logger.LogWarning("Application {ApplicationId} not found — skipping.", applicationId);
                return;
            }

            // Mark in-flight so polling clients see the transition Pending → Processing.
            application.Status = JobApplicationStatus.Processing;
            await db.SaveChangesAsync(ct);

            try
            {
                // ── TODO: swap BuildMockResumeData() with real LLM output when AI is wired in ──
                var mockResumeData = BuildMockResumeData();
                const string mockCoverLetter =
                    "Dear Hiring Manager,\n\n" +
                    "I am excited to apply for this position. My background aligns strongly with " +
                    "your requirements and I am confident I can add immediate value to your team.\n\n" +
                    "Thank you for considering my application. I look forward to discussing this " +
                    "opportunity further.\n\nSincerely,\nJane Smith";

                var resumeResult = await _resumeGenerator.GenerateAsync(
                    applicationId, mockResumeData, ct);

                var coverLetterResult = await _coverLetterGenerator.GenerateAsync(
                    applicationId, mockCoverLetter, mockResumeData.FullName, ct);

                application.ResumePath      = resumeResult.FilePath;
                application.CoverLetterPath = coverLetterResult.FilePath;
                application.Status          = JobApplicationStatus.Completed;
                await db.SaveChangesAsync(ct);

                _logger.LogInformation(
                    "Application {ApplicationId} completed. PDF={PdfPath} DOCX={DocxPath}",
                    applicationId, resumeResult.FilePath, coverLetterResult.FilePath);

                _notifier.Notify(applicationId, JobApplicationStatus.Completed);
            }
            catch (OperationCanceledException)
            {
                // Host is shutting down mid-flight.
                // Leave status as Processing — it will be recoverable on restart.
                _logger.LogWarning("Processing cancelled for application {ApplicationId}.", applicationId);
                throw;
            }
            catch (Exception ex)
            {
                application.Status = JobApplicationStatus.Failed;
                // Use CancellationToken.None so we persist the failure even if ct fired.
                await db.SaveChangesAsync(CancellationToken.None);

                _logger.LogError(ex, "AI processing failed for application {ApplicationId}.", applicationId);
                _notifier.Notify(applicationId, JobApplicationStatus.Failed);
            }
        }

        // ── Mock data (replaced by real AI output in a future step) ──────────

        /// <summary>
        /// Returns hardcoded <see cref="TailoredResumeData"/> that exercises all
        /// sections of the PDF layout. Replace with real LLM output in Step 5.
        /// </summary>
        private static TailoredResumeData BuildMockResumeData() => new()
        {
            FullName = "Jane Smith",
            Email    = "jane.smith@example.com",
            Phone    = "+1 (555) 123-4567",
            Summary  = "Results-driven software engineer with 6+ years building scalable " +
                       "distributed systems. Passionate about clean architecture and developer experience.",
            Skills   = new List<string> { "C#", ".NET 8", "React", "PostgreSQL", "Docker", "Azure" },
            Experiences = new List<ResumeExperienceEntry>
            {
                new()
                {
                    JobTitle = "Senior Software Engineer",
                    Company  = "Acme Corp",
                    Duration = "Jan 2021 – Present",
                    Bullets  = new List<string>
                    {
                        "Led migration of monolith to microservices, reducing deploy time by 60 %.",
                        "Designed event-driven pipeline processing 500 k messages/day.",
                        "Mentored 3 junior engineers through structured code reviews."
                    }
                },
                new()
                {
                    JobTitle = "Software Engineer",
                    Company  = "Beta Ltd",
                    Duration = "Jun 2018 – Dec 2020",
                    Bullets  = new List<string>
                    {
                        "Built REST APIs consumed by 200 k+ monthly active users.",
                        "Reduced p95 response time from 800 ms to 120 ms via caching."
                    }
                }
            },
            Education = new List<ResumeEducationEntry>
            {
                new()
                {
                    Degree      = "B.Sc. Computer Science",
                    Institution = "State University",
                    Year        = "2018"
                }
            }
        };
    }
}
