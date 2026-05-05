using System.Linq;
using System.Text;
using ResuMatch.Domain;

namespace ResuMatch.Application
{
    /// <summary>
    /// Builds structured XML prompt strings for LLM agents.
    /// Centralised here so both <see cref="ApplicationService"/> and
    /// <see cref="ResuMatch.Infrastructure.ApplicationProcessingService"/> share
    /// one consistent prompt format (DRY).
    /// </summary>
    public static class PromptBuilder
    {
        /// <summary>
        /// Serialises a <see cref="UserProfile"/> + job details into a structured
        /// XML user prompt ready to be passed to <see cref="ResumeAgent"/>.
        /// </summary>
        public static string BuildResumeUserPrompt(
            UserProfile profile,
            string jobTitle,
            string companyName,
            string jobDescription)
        {
            return BuildBaseResumePrompt(profile, jobTitle, companyName, jobDescription, null);
        }

        public static string BuildResumeRetryPrompt(
            UserProfile profile,
            string jobTitle,
            string companyName,
            string jobDescription,
            string previousOutput,
            string validationFeedback)
        {
            var basePrompt = BuildBaseResumePrompt(profile, jobTitle, companyName, jobDescription, null);

            return $"""
                {basePrompt}

                <previous_attempt>
                {previousOutput}
                </previous_attempt>

                <correction_required>
                Your previous output had these quality issues. Fix ALL of them:
                {validationFeedback}
                Do not repeat these mistakes. Apply the bullet formula strictly.
                </correction_required>
                """;
        }

        private static string BuildBaseResumePrompt(
            UserProfile profile,
            string jobTitle,
            string companyName,
            string jobDescription,
            List<string>? extractedKeywords)
        {
            var workBlocks = BuildWorkBlocks(profile);
            var eduBlocks = BuildEduBlocks(profile);
            var skillsCsv = string.Join(", ", profile.Skills ?? []);
            
            string keywordsSection = "";
            if (extractedKeywords != null && extractedKeywords.Any())
            {
                var keywordsXml = string.Join(", ", extractedKeywords.Select(k => $"\"{k}\""));
                keywordsSection = $"""
                    <extracted_keywords>
                    [{keywordsXml}]
                    </extracted_keywords>
                    """;
            }

            return $"""
                <few_shot_examples>
                <example seniority="entry-level">
                  <original_bullet>Helped with social media posting and content creation</original_bullet>
                  <jd_keywords>content strategy, social media management, engagement metrics, scheduling tools</jd_keywords>
                  <rewritten_bullet>Managed social media content scheduling across 3 platforms, supporting engagement metrics tracking and audience growth initiatives</rewritten_bullet>
                </example>
                <example seniority="mid-level">
                  <original_bullet>Worked on backend API development for the company platform</original_bullet>
                  <jd_keywords>REST APIs, Node.js, microservices, CI/CD, system reliability</jd_keywords>
                  <rewritten_bullet>Developed 12 REST API endpoints in Node.js supporting microservices architecture, integrated into CI/CD pipeline for continuous deployment</rewritten_bullet>
                </example>
                <example seniority="senior-manager">
                  <original_bullet>Led the HR team and handled recruitment</original_bullet>
                  <jd_keywords>talent acquisition strategy, workforce planning, stakeholder management, employer branding</jd_keywords>
                  <rewritten_bullet>Directed talent acquisition strategy for 50+ annual hires, partnering with senior stakeholders on workforce planning and employer branding initiatives</rewritten_bullet>
                </example>
                </few_shot_examples>

                {keywordsSection}

                <job_description>
                  <job_title>{jobTitle}</job_title>
                  <company_name>{companyName}</company_name>
                  <description>
                  {jobDescription}
                  </description>
                </job_description>

                <profile>
                  <summary>{profile.Summary}</summary>
                  <skills>{skillsCsv}</skills>
                  <work_experience>
                    {workBlocks}
                  </work_experience>
                  <education>
                    {eduBlocks}
                  </education>
                </profile>

                <task>
                Step 1 — Keyword analysis: Identify the 10-12 most critical ATS keywords from the job description. 
                Think about: required skills, tools, technologies, role-specific verbs, and certifications.

                Step 2 — Profile mapping: For each keyword, identify which part of the candidate profile 
                truthfully supports it. Note gaps (keywords with no profile evidence — do NOT fabricate these).

                Step 3 — Rewrite: Using the bullet formula and ATS mechanics from your instructions, 
                rewrite each experience block. Lead every experience with its most keyword-dense bullet.
                Rewrite the summary to include the JD job title and top 3 matched keywords.

                Step 4 — Skills: Filter and reorder the skills list by JD relevance. 
                Add any JD keywords that appear in the profile content but were missing from the skills list.

                Step 5 — Output: Return the JSON schema exactly as specified. No extra fields. No markdown.
                </task>

                Think step by step before writing. Prioritize keyword alignment over originality.
                """;
        }


        public static string BuildKeywordExtractionPrompt(string jobDescription)
        {
            return $"""
                Extract the top 15 most important ATS keywords from this job description.
                Focus on: required skills, tools, technologies, certifications, and role-specific verbs.
                Return ONLY a JSON array of strings. No explanation.
                Example: ["C#", ".NET Core", "Azure", "CI/CD", "microservices"]

                JOB DESCRIPTION:
                {jobDescription}
                """;
        }

        // ── Private helpers ──────────────────────────────────────────────────

        private static string BuildWorkBlocks(UserProfile profile)
        {
            var sb = new StringBuilder();
            foreach (var w in profile.WorkExperiences ?? [])
            {
                var end = w.IsCurrent ? "Present" : $"{w.EndMonth:D2}/{w.EndYear}";
                var bullets = string.Join("\n    ", w.BulletPoints.Select(b => $"<bullet>{b}</bullet>"));
                sb.AppendLine($"""
                    <experience>
                      <job_title>{w.JobTitle}</job_title>
                      <company>{w.CompanyName}</company>
                      <duration>{w.StartMonth:D2}/{w.StartYear} – {end}</duration>
                      <bullets>
                        {bullets}
                      </bullets>
                    </experience>
                    """);
            }
            return sb.ToString();
        }

        private static string BuildEduBlocks(UserProfile profile)
        {
            var sb = new StringBuilder();
            foreach (var e in profile.Educations ?? [])
            {
                var end = e.EndMonth.HasValue ? $"{e.EndMonth:D2}/{e.EndYear}" : "Present";
                sb.AppendLine($"""
                    <degree>
                      <programme>{e.ProgrammeName}</programme>
                      <institution>{e.InstitutionName}</institution>
                      <duration>{e.StartMonth:D2}/{e.StartYear} – {end}</duration>
                    </degree>
                    """);
            }
            return sb.ToString();
        }
    }
}