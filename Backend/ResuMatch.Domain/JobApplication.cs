using System;

namespace ResuMatch.Domain
{
    /// <summary>
    /// Represents a single job application created by a user.
    /// The AI generation pipeline runs asynchronously after creation;
    /// <see cref="Status"/> reflects where the application is in the pipeline.
    /// </summary>
    public class JobApplication
    {
        /// <summary>Primary key.</summary>
        public Guid Id { get; set; }

        /// <summary>Foreign key — the authenticated user who created this application.</summary>
        public Guid UserId { get; set; }

        /// <summary>Full text of the job posting (50–20,000 chars).</summary>
        public string JobDescription { get; set; } = string.Empty;

        /// <summary>Optional job title supplied at creation time — improves AI output.</summary>
        public string? JobTitle { get; set; }

        /// <summary>Optional company name supplied at creation time — improves AI output.</summary>
        public string? CompanyName { get; set; }

        /// <summary>
        /// Lifecycle status of the application.
        /// <list type="bullet">
        ///   <item><term>Pending</term><description>Saved to DB; background job not yet started.</description></item>
        ///   <item><term>Processing</term><description>Background job has picked it up and AI agents are running.</description></item>
        ///   <item><term>Completed</term><description>AI finished successfully; PDF/DOCX files are available.</description></item>
        ///   <item><term>Failed</term><description>AI pipeline threw an unrecoverable error.</description></item>
        /// </list>
        /// </summary>
        public string Status { get; set; } = JobApplicationStatus.Pending;

        /// <summary>Structured tailored resume produced by the AI agent (JSON). Null until Completed.</summary>
        public string? TailoredResumeJson { get; set; }

        /// <summary>Cover letter prose produced by the AI agent. Null until Completed.</summary>
        public string? CoverLetter { get; set; }

        /// <summary>Absolute filesystem path to the generated PDF resume. Null until Completed.</summary>
        public string? ResumePath { get; set; }

        /// <summary>Absolute filesystem path to the generated DOCX cover letter. Null until Completed.</summary>
        public string? CoverLetterPath { get; set; }

        /// <summary>UTC timestamp of when the application record was first created.</summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>Stores warnings or quality feedback from the AI generation pipeline.</summary>
        public string? QualityWarning { get; set; }
    }

    /// <summary>
    /// String constants for <see cref="JobApplication.Status"/>.
    /// Using constants avoids magic strings scattered across the codebase.
    /// </summary>
    public static class JobApplicationStatus
    {
        /// <summary>Application saved; background job not yet started.</summary>
        public const string Pending    = "Pending";

        /// <summary>Background job has started; AI agents are running.</summary>
        public const string Processing = "Processing";

        /// <summary>AI completed successfully; output files are ready to download.</summary>
        public const string Completed  = "Completed";

        /// <summary>AI pipeline failed; the application can be retried.</summary>
        public const string Failed     = "Failed";
    }
}

