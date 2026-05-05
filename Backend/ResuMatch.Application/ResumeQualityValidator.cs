using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using ResuMatch.Application.DTOs;

namespace ResuMatch.Application
{
    public class ResumeQualityValidator
    {
        private static readonly string[] WeakVerbs =
        {
            "worked", "helped", "assisted", "was responsible", "involved in",
            "contributed", "participated", "supported", "aided"
        };

        public ValidationResult Validate(string resumeJson, List<string> jdKeywords)
        {
            if (string.IsNullOrWhiteSpace(resumeJson))
            {
                return new ValidationResult(
                    new List<string> { "Resume JSON is empty." },
                    0,
                    false,
                    "Resume generation failed: empty response.");
            }

            LlmResumeOutputDto resume;
            try
            {
                resume = JsonSerializer.Deserialize<LlmResumeOutputDto>(resumeJson)
                         ?? throw new JsonException("Deserialization returned null.");
            }
            catch (JsonException ex)
            {
                return new ValidationResult(
                    new List<string> { $"Invalid JSON: {ex.Message}" },
                    0,
                    false,
                    "Resume generation failed: invalid JSON format.");
            }

            var issues = new List<string>();

            // 1. Check bullets in each experience
            foreach (var exp in resume.Experiences ?? Enumerable.Empty<LlmExperience>())
            {
                foreach (var bullet in exp.Bullets ?? Enumerable.Empty<string>())
                {
                    // Check word count
                    var wordCount = bullet.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Length;
                    if (wordCount > 20)
                    {
                        issues.Add($"Bullet too long ({wordCount} words): \"{Truncate(bullet, 50)}\"");
                    }

                    // Check weak verbs
                    var bulletTrimmed = bullet.Trim();
                    if (WeakVerbs.Any(wv => bulletTrimmed.StartsWith(wv, StringComparison.OrdinalIgnoreCase)))
                    {
                        var foundVerb = WeakVerbs.First(wv => bulletTrimmed.StartsWith(wv, StringComparison.OrdinalIgnoreCase));
                        issues.Add($"Bullet starts with weak verb '{foundVerb}': \"{Truncate(bullet, 50)}\"");
                    }
                }
            }

            // 2. Keyword coverage
            var allBullets = (resume.Experiences ?? Enumerable.Empty<LlmExperience>())
                .SelectMany(e => e.Bullets ?? Enumerable.Empty<string>());
            
            var combinedText = string.Join(" ", allBullets.Concat(new[] { resume.Summary ?? "" })).ToLowerInvariant();
            
            int matchedCount = 0;
            if (jdKeywords != null && jdKeywords.Any())
            {
                foreach (var keyword in jdKeywords)
                {
                    if (combinedText.Contains(keyword.ToLowerInvariant()))
                    {
                        matchedCount++;
                    }
                }
            }

            double coveragePercent = jdKeywords == null || !jdKeywords.Any() 
                ? 100 
                : (double)matchedCount / jdKeywords.Count * 100;

            if (coveragePercent < 55)
            {
                issues.Add($"Low keyword coverage: {coveragePercent:F0}% (Matched {matchedCount} of {jdKeywords?.Count ?? 0})");
            }

            // 3. Final assessment
            bool isAcceptable = coveragePercent >= 55 && issues.Count <= 3;
            string? qualityWarning = isAcceptable 
                ? null 
                : $"Resume generated with quality warnings: {issues.Count} issues found, {coveragePercent:F0}% keyword coverage.";

            return new ValidationResult(issues, coveragePercent, isAcceptable, qualityWarning);
        }

        private static string Truncate(string text, int maxLength)
        {
            if (string.IsNullOrEmpty(text)) return text;
            return text.Length <= maxLength ? text : text.Substring(0, maxLength) + "...";
        }
    }

    public record ValidationResult(
        List<string> Issues,
        double KeywordCoveragePercent,
        bool IsAcceptable,
        string? QualityWarning);
}
