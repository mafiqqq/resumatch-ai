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
            var workBlocks = BuildWorkBlocks(profile);
            var eduBlocks = BuildEduBlocks(profile);
            var skillsCsv = string.Join(", ", profile.Skills ?? []);

            return $"""
                Tailor the following candidate profile to the job description below. Apply all ATS optimization rules.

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
                1. Identify the top 8–12 keywords/skills from the job description
                2. Cross-reference with the candidate's actual experience
                3. Rewrite each bullet to lead with matched keywords where truthfully applicable
                4. Rewrite the summary to speak directly to the target role and company
                5. Return the result as a JSON object matching the schema in your instructions
                </task>

                Think step by step before writing. Prioritize keyword alignment over originality.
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