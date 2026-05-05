using System;
using System.Linq;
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
    /// Hosted service that runs once on startup to recover applications
    /// stuck in 'Pending' or 'Processing' status by re-enqueuing them.
    /// </summary>
    public sealed class StartupRecoveryService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IApplicationQueue _queue;
        private readonly ILogger<StartupRecoveryService> _logger;

        public StartupRecoveryService(
            IServiceScopeFactory scopeFactory,
            IApplicationQueue queue,
            ILogger<StartupRecoveryService> logger)
        {
            _scopeFactory = scopeFactory;
            _queue = queue;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("StartupRecoveryService: checking for stuck applications...");

            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();

            try
            {
                var stuckApps = await db.Applications
                    .Where(a => a.Status == JobApplicationStatus.Processing
                             || a.Status == JobApplicationStatus.Pending)
                    .Select(a => a.Id)
                    .ToListAsync(stoppingToken);

                if (stuckApps.Count == 0)
                {
                    _logger.LogInformation("StartupRecoveryService: no stuck applications found.");
                    return;
                }

                _logger.LogInformation("StartupRecoveryService: recovering {Count} stuck applications.", stuckApps.Count);

                foreach (var id in stuckApps)
                {
                    _logger.LogDebug("StartupRecoveryService: re-enqueuing application {ApplicationId}.", id);
                    await _queue.EnqueueAsync(id);
                }

                _logger.LogInformation("StartupRecoveryService: recovery complete.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "StartupRecoveryService: failed to recover applications.");
            }
        }
    }
}
