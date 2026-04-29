using System;
using System.Threading;
using System.Threading.Tasks;

namespace ResuMatch.Application
{
    /// <summary>
    /// Generates a formatted DOCX cover letter and persists it under the
    /// configured storage path.
    /// </summary>
    public interface ICoverLetterFileGenerator
    {
        /// <summary>
        /// Builds the cover letter DOCX and writes it to
        /// <c>/storage/cover-letters/{applicationId}.docx</c>.
        /// </summary>
        /// <param name="applicationId">Used as the file name.</param>
        /// <param name="coverLetterText">Plain prose text from the AI agent.</param>
        /// <param name="applicantName">Placed in the document header.</param>
        /// <param name="ct">Optional cancellation token.</param>
        /// <returns>Absolute file path and the UTC time the file was written.</returns>
        Task<GenerateFileResult> GenerateAsync(
            Guid applicationId,
            string coverLetterText,
            string applicantName,
            CancellationToken ct = default);
    }
}
