using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ResuMatch.Application.DTOs
{
    // ─────────────────────────────────────────────
    // Work Experience
    // ─────────────────────────────────────────────

    public class CreateWorkExperienceDto
    {
        [Required] public string JobTitle { get; set; } = string.Empty;
        [Required] public string CompanyName { get; set; } = string.Empty;
        public List<string> BulletPoints { get; set; } = new();

        [Range(1, 12)] public int StartMonth { get; set; }
        [Range(1900, 2100)] public int StartYear { get; set; }

        public int? EndMonth { get; set; }
        public int? EndYear { get; set; }
        public bool IsCurrent { get; set; }
    }

    public class UpdateWorkExperienceDto : CreateWorkExperienceDto { }

    public class WorkExperienceDto
    {
        public Guid Id { get; set; }
        public string JobTitle { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public List<string> BulletPoints { get; set; } = new();
        public int StartMonth { get; set; }
        public int StartYear { get; set; }
        public int? EndMonth { get; set; }
        public int? EndYear { get; set; }
        public bool IsCurrent { get; set; }
    }

    // ─────────────────────────────────────────────
    // Education
    // ─────────────────────────────────────────────

    public class CreateEducationDto
    {
        [Required] public string ProgrammeName { get; set; } = string.Empty;
        [Required] public string InstitutionName { get; set; } = string.Empty;

        [Range(1, 12)] public int StartMonth { get; set; }
        [Range(1900, 2100)] public int StartYear { get; set; }

        public int? EndMonth { get; set; }
        public int? EndYear { get; set; }
    }

    public class UpdateEducationDto : CreateEducationDto { }

    public class EducationDto
    {
        public Guid Id { get; set; }
        public string ProgrammeName { get; set; } = string.Empty;
        public string InstitutionName { get; set; } = string.Empty;
        public int StartMonth { get; set; }
        public int StartYear { get; set; }
        public int? EndMonth { get; set; }
        public int? EndYear { get; set; }
    }

    // ─────────────────────────────────────────────
    // Profile
    // ─────────────────────────────────────────────

    /// <summary>Full profile response returned by GET /api/profile</summary>
    public class UserProfileDto
    {
        public Guid Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public List<string> Skills { get; set; } = new();
        public List<WorkExperienceDto> WorkExperiences { get; set; } = new();
        public List<EducationDto> Educations { get; set; } = new();
    }

    public class UpdateBasicInfoDto
    {
        [Required] public string FullName { get; set; } = string.Empty;
        [Required] public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
    }

    public class UpdateSummaryDto
    {
        [Required] public string Summary { get; set; } = string.Empty;
    }

    public class UpdateSkillsDto
    {
        [Required] public List<string> Skills { get; set; } = new();
    }
}
