using System;
using System.Threading;
using System.Threading.Tasks;

namespace ResuMatch.Application
{
    /// <summary>
    /// In-process pub/sub bridge used by Server-Sent Events (SSE) endpoints.
    /// The background processing service calls <see cref="Notify"/> when a job
    /// finishes; SSE controller actions await <see cref="WaitForCompletionAsync"/>
    /// and stream the result to the browser without polling the database.
    /// </summary>
    public interface IStatusNotifier
    {
        /// <summary>
        /// Returns a <see cref="Task{TResult}"/> that completes when
        /// <see cref="Notify"/> is called for the same <paramref name="applicationId"/>.
        /// The result value is the final status string (e.g. "Completed" or "Failed").
        /// The task is cancelled when <paramref name="cancellationToken"/> fires
        /// (i.e. the client disconnects).
        /// </summary>
        Task<string> WaitForCompletionAsync(Guid applicationId, CancellationToken cancellationToken);

        /// <summary>
        /// Signals all callers currently awaiting <paramref name="applicationId"/>
        /// with the new <paramref name="status"/> value.
        /// Safe to call with no subscribers (no-op).
        /// </summary>
        void Notify(Guid applicationId, string status);
    }
}
