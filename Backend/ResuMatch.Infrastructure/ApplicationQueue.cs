using System;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using ResuMatch.Application;

namespace ResuMatch.Infrastructure
{
    /// <summary>
    /// <see cref="Channel{T}"/>-backed implementation of <see cref="IApplicationQueue"/>.
    /// Registered as a singleton so the HTTP layer and the hosted service share the
    /// same channel instance.
    /// The channel is unbounded and single-reader (one background worker consumes it).
    /// </summary>
    public sealed class ApplicationQueue : IApplicationQueue
    {
        private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>(
            new UnboundedChannelOptions { SingleReader = true });

        /// <summary>
        /// Exposes the reader side to <see cref="ApplicationProcessingService"/>.
        /// Only the processing service should access this property.
        /// </summary>
        public ChannelReader<Guid> Reader => _channel.Reader;

        /// <inheritdoc/>
        public ValueTask EnqueueAsync(Guid applicationId, CancellationToken ct = default)
            => _channel.Writer.WriteAsync(applicationId, ct);
    }
}
