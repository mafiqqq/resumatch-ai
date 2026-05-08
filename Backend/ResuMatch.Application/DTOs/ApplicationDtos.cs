using System;
using System.ComponentModel.DataAnnotations;

namespace ResuMatch.Application.DTOs
{
    // ─────────────────────────────────────────────
    // Request DTOs
    // ─────────────────────────────────────────────

    /// <summary>
    /// Body for POST /api/applications.
    /// Only the job description is required; title and company are optional
    /// context that improves AI output quality.
    ///
    /// <para>
    /// <b>Why plain string — no base64 or chunking needed:</b>
    /// ASP.NET Core uses <c>System.Text.Json</c> to deserialise the request body.
    /// A JSON string field of 3,000–20,000 characters is at most ~20 KB,
    /// which is trivially below Kestrel's default 28.6 MB body limit.
    /// No special encoding or multi-part upload is required.
    /// </para>
    /// </summary>
    public class CreateJobApplicationRequest
    {
        /// <summary>
        /// The full text of the job posting.
        /// Must be between 50 and 20,000 characters.
        /// Typical job descriptions range from 300 to 5,000 characters;
        /// the upper limit guards against accidental or malicious oversized payloads.
        /// </summary>
        [Required]
        [MinLength(50,    ErrorMessage = "Job description must be at least 50 characters.")]
        [MaxLength(20000, ErrorMessage = "Job description must not exceed 20,000 characters.")]
        public string JobDescription { get; set; } = string.Empty;

        /// <summary>Optional job title (e.g. "Senior Software Engineer"). Improves AI output quality.</summary>
        public string? JobTitle { get; set; }

        /// <summary>Optional company name (e.g. "Acme Corp"). Improves AI output quality.</summary>
        public string? CompanyName { get; set; }
    }

    // ─────────────────────────────────────────────
    // Response DTOs
    // ─────────────────────────────────────────────

    /// <summary>Returned immediately after POST /api/applications (before generation).</summary>
    public class CreateJobApplicationResponse
    {
        /// <summary>The newly-created application ID — use this to poll or stream status.</summary>
        public Guid ApplicationId { get; set; }

        /// <summary>Always "Pending" on creation — background job hasn't started yet.</summary>
        public string Status { get; set; } = string.Empty;
    }

    /// <summary>
    /// Returned by GET /api/applications/{id}/status (polling endpoint)
    /// and streamed as an SSE event by GET /api/applications/{id}/status/stream.
    /// </summary>
    public class ApplicationStatusResponse
    {
        /// <summary>The application being tracked.</summary>
        public Guid ApplicationId { get; set; }

        /// <summary>
        /// Current lifecycle status.
        /// One of: <c>Pending</c>, <c>Processing</c>, <c>Completed</c>, <c>Failed</c>.
        /// </summary>
        public string Status { get; set; } = string.Empty;
    }

    /// <summary>Returned by POST /api/applications/{id}/generate on success.</summary>
    public class GenerateResponse
    {
        /// <summary>Tailored resume text produced by the AI agent.</summary>
        public string Resume { get; set; } = string.Empty;

        /// <summary>Cover letter prose produced by the AI agent.</summary>
        public string CoverLetter { get; set; } = string.Empty;
    }

    /// <summary>Lightweight list item — optimised for the UI history table / Sankey chart.</summary>
    public class JobApplicationListDto
    {
        /// <summary>Application ID.</summary>
        public Guid Id { get; set; }

        /// <summary>Optional job title supplied at creation.</summary>
        public string? JobTitle { get; set; }

        /// <summary>Optional company name supplied at creation.</summary>
        public string? CompanyName { get; set; }

        /// <summary>Current lifecycle status string.</summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>UTC timestamp of creation.</summary>
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// Full application details — returned by GET /api/applications/{id}.
    /// Used for the "Detail View" in the UI where the user can review the JD,
    /// tailored resume, and cover letter.
    /// </summary>
    public class JobApplicationDetailDto
    {
        public Guid Id { get; set; }
        public string? JobTitle { get; set; }
        public string? CompanyName { get; set; }
        public string JobDescription { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
