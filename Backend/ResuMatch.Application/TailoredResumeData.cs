using System.Collections.Generic;

namespace ResuMatch.Application
{
    /// <summary>
    /// Structured resume content produced by the AI agent.
    /// This is the input to <see cref="IResumeFileGenerator"/>.
    /// </summary>
    public class TailoredResumeData
    {
        /// <summary>Candidate's full name — displayed in the PDF header.</summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>Contact email address.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Contact phone number.</summary>
        public string Phone { get; set; } = string.Empty;

        /// <summary>Two-to-four sentence professional summary tailored to the role.</summary>
        public string Summary { get; set; } = string.Empty;

        /// <summary>Work experience entries, most recent first.</summary>
        public List<ResumeExperienceEntry> Experiences { get; set; } = new();

        /// <summary>Skills list — technologies, tools, methodologies.</summary>
        public List<string> Skills { get; set; } = new();

        /// <summary>Education entries.</summary>
        public List<ResumeEducationEntry> Education { get; set; } = new();
    }

    /// <summary>One position in the work experience section of the resume.</summary>
    public class ResumeExperienceEntry
    {
        /// <summary>Job title held (e.g. "Senior Software Engineer").</summary>
        public string JobTitle { get; set; } = string.Empty;

        /// <summary>Employer name.</summary>
        public string Company { get; set; } = string.Empty;

        /// <summary>Human-readable date range (e.g. "Jan 2022 – Present").</summary>
        public string Duration { get; set; } = string.Empty;

        /// <summary>Achievement bullets — each is a single concise statement.</summary>
        public List<string> Bullets { get; set; } = new();
    }

    /// <summary>One entry in the education section of the resume.</summary>
    public class ResumeEducationEntry
    {
        /// <summary>Degree or qualification name.</summary>
        public string Degree { get; set; } = string.Empty;

        /// <summary>Institution name.</summary>
        public string Institution { get; set; } = string.Empty;

        /// <summary>Graduation year or date range.</summary>
        public string Year { get; set; } = string.Empty;
    }

    /// <summary>Returned by both file-generation tools after the file is written to disk.</summary>
    public record GenerateFileResult(string FilePath, DateTime GeneratedAt);
}
