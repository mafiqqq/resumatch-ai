using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ResuMatch.Application;
using ResuMatch.Domain;

namespace ResuMatch.Infrastructure
{
    /// <summary>
    /// Long-running <see cref="BackgroundService"/> that consumes application IDs
    /// from <see cref="ApplicationQueue"/> and delegates AI processing to
    /// <see cref="ApplicationService.GenerateForBackgroundAsync"/>.
    ///
    /// Intentionally thin — owns only the queue loop and status transitions.
    /// All AI orchestration logic lives in <see cref="ApplicationService"/>.
    /// </summary>
    public sealed class ApplicationProcessingService : BackgroundService
    {
        private readonly ApplicationQueue _queue;
        private readonly IStatusNotifier _notifier;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IResumeFileGenerator _resumeGenerator;
        private readonly ICoverLetterFileGenerator _coverLetterGenerator;
        private readonly ILogger<ApplicationProcessingService> _logger;

        public ApplicationProcessingService(
            ApplicationQueue queue,
            IStatusNotifier notifier,
            IServiceScopeFactory scopeFactory,
            IResumeFileGenerator resumeGenerator,
            ICoverLetterFileGenerator coverLetterGenerator,
            ILogger<ApplicationProcessingService> logger)
        {
            _queue = queue;
            _notifier = notifier;
            _scopeFactory = scopeFactory;
            _resumeGenerator = resumeGenerator;
            _coverLetterGenerator = coverLetterGenerator;
            _logger = logger;
        }

        /// <inheritdoc/>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("ApplicationProcessingService started.");

            await foreach (var applicationId in _queue.Reader.ReadAllAsync(stoppingToken))
            {
                await ProcessAsync(applicationId, stoppingToken);
            }

            _logger.LogInformation("ApplicationProcessingService stopped.");
        }

        // ── Private ──────────────────────────────────────────────────────────

        /// <summary>
        /// Processes a single application end-to-end:
        /// sets Processing → delegates to AI pipeline → generates files → Completed or Failed.
        /// </summary>
        private async Task ProcessAsync(Guid applicationId, CancellationToken ct)
        {
            _logger.LogInformation("Processing application {ApplicationId}.", applicationId);

            // Each job gets its own DI scope so scoped services (EF DbContext) are isolated.
            await using var scope = _scopeFactory.CreateAsyncScope();
            var appService = scope.ServiceProvider.GetRequiredService<ApplicationService>();

            try
            {
                // Delegate the full AI pipeline to ApplicationService.
                // It handles status transitions to Completed/Failed internally.
                var result = await appService.GenerateForBackgroundAsync(applicationId);

                // Deserialize the tailored resume JSON into the strongly-typed model
                // needed by the file generators.
                var resumeData = await appService.GetTailoredResumeDataAsync(applicationId);

                // Generate the physical PDF and DOCX files
                var resumeFile = await _resumeGenerator.GenerateAsync(applicationId, resumeData, ct);
                var coverLetterFile = await _coverLetterGenerator.GenerateAsync(
                    applicationId, result.CoverLetter, resumeData.FullName, ct);

                // Persist file paths — reuse the scoped DbContext via appService
                await appService.PersistFilePathsAsync(
                    applicationId, resumeFile.FilePath, coverLetterFile.FilePath);

                _logger.LogInformation(
                    "Application {ApplicationId} fully completed. Resume={ResumePath} CoverLetter={CoverLetterPath}",
                    applicationId, resumeFile.FilePath, coverLetterFile.FilePath);

                _notifier.Notify(applicationId, JobApplicationStatus.Completed);
            }
            catch (OperationCanceledException)
            {
                // Host is shutting down — leave status as Processing for recovery on restart.
                _logger.LogWarning(
                    "Processing cancelled for application {ApplicationId} — will recover on restart.",
                    applicationId);
                throw;
            }
            catch (Exception ex)
            {
                // ApplicationService already persisted Failed status during the AI step.
                // Log here for observability at the worker level.
                _logger.LogError(ex,
                    "Processing pipeline failed for application {ApplicationId}.", applicationId);

                _notifier.Notify(applicationId, JobApplicationStatus.Failed);
            }
        }
    }
}