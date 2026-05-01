using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ResuMatch.Application.DTOs
{
    /// <summary>
    /// Intermediate DTO that maps directly to the JSON schema returned by
    /// <see cref="ResumeAgent"/>. After deserialisation, this is merged with
    /// contact details from <see cref="ResuMatch.Domain.UserProfile"/> to
    /// produce a <see cref="TailoredResumeData"/> for PDF generation.
    /// </summary>
    public sealed class LlmResumeOutputDto
    {
        [JsonPropertyName("summary")]
        public string Summary { get; init; } = string.Empty;

        [JsonPropertyName("skills")]
        public List<string> Skills { get; init; } = [];

        [JsonPropertyName("experiences")]
        public List<LlmExperience> Experiences { get; init; } = [];

        [JsonPropertyName("educations")]
        public List<LlmEducation> Educations { get; init; } = [];
    }

    public sealed class LlmExperience
    {
        [JsonPropertyName("jobTitle")]
        public string JobTitle { get; init; } = string.Empty;

        [JsonPropertyName("companyName")]
        public string CompanyName { get; init; } = string.Empty;

        [JsonPropertyName("duration")]
        public string Duration { get; init; } = string.Empty;

        [JsonPropertyName("bullets")]
        public List<string> Bullets { get; init; } = [];
    }

    public sealed class LlmEducation
    {
        [JsonPropertyName("programmeName")]
        public string ProgrammeName { get; init; } = string.Empty;

        [JsonPropertyName("institutionName")]
        public string InstitutionName { get; init; } = string.Empty;

        [JsonPropertyName("duration")]
        public string Duration { get; init; } = string.Empty;
    }
}