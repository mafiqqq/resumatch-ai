using System;
using System.Threading;
using System.Threading.Tasks;

namespace ResuMatch.Application
{
    /// <summary>
    /// Generates a single-page PDF resume from structured <see cref="TailoredResumeData"/>
    /// and persists it under the configured storage path.
    /// </summary>
    public interface IResumeFileGenerator
    {
        /// <summary>
        /// Renders the resume PDF and writes it to
        /// <c>/storage/resumes/{applicationId}.pdf</c>.
        /// </summary>
        /// <param name="applicationId">Used as the file name.</param>
        /// <param name="resumeData">Structured resume content from the AI agent.</param>
        /// <param name="ct">Optional cancellation token.</param>
        /// <returns>Absolute file path and the UTC time the file was written.</returns>
        Task<GenerateFileResult> GenerateAsync(
            Guid applicationId,
            TailoredResumeData resumeData,
            CancellationToken ct = default);
    }
}
