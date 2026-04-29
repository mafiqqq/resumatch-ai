using System;
using System.Threading;
using System.Threading.Tasks;

namespace ResuMatch.Application
{
    /// <summary>
    /// Abstraction over the in-process channel queue that carries application IDs
    /// to the background AI processing service.
    /// Placing this interface in the Application layer keeps the service free of
    /// any Infrastructure dependency.
    /// </summary>
    public interface IApplicationQueue
    {
        /// <summary>
        /// Enqueues <paramref name="applicationId"/> for background AI processing.
        /// The call is non-blocking and returns before any processing begins.
        /// </summary>
        /// <param name="applicationId">ID of the newly-created application.</param>
        /// <param name="ct">Optional cancellation token.</param>
        ValueTask EnqueueAsync(Guid applicationId, CancellationToken ct = default);
    }
}
