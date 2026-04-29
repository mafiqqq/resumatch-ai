using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ResuMatch.Application;

namespace ResuMatch.Infrastructure
{
    /// <summary>
    /// Thread-safe, in-process implementation of <see cref="IStatusNotifier"/>.
    /// Uses a <see cref="ConcurrentDictionary{TKey,TValue}"/> of
    /// <see cref="TaskCompletionSource{TResult}"/> lists so multiple SSE clients
    /// can simultaneously watch the same application.
    /// Registered as a singleton — lifetime matches the process.
    /// </summary>
    public sealed class StatusNotifier : IStatusNotifier
    {
        private readonly ConcurrentDictionary<Guid, List<TaskCompletionSource<string>>> _subscriptions = new();
        private readonly object _lock = new();

        /// <inheritdoc/>
        public Task<string> WaitForCompletionAsync(Guid applicationId, CancellationToken cancellationToken)
        {
            var tcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);

            // Cancel the TCS when the client disconnects so we don't leak memory.
            cancellationToken.Register(
                () => tcs.TrySetCanceled(),
                useSynchronizationContext: false);

            lock (_lock)
            {
                var list = _subscriptions.GetOrAdd(applicationId, _ => new List<TaskCompletionSource<string>>());
                list.Add(tcs);
            }

            return tcs.Task;
        }

        /// <inheritdoc/>
        public void Notify(Guid applicationId, string status)
        {
            List<TaskCompletionSource<string>>? waiters;

            lock (_lock)
            {
                _subscriptions.TryRemove(applicationId, out waiters);
            }

            if (waiters is null) return;

            foreach (var tcs in waiters)
                tcs.TrySetResult(status);
        }
    }
}
