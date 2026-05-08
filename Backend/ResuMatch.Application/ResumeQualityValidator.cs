using System;
using System.Collections.Generic;
using System.Linq;

namespace ResuMatch.Application
{
    public class ValidationResult
    {
        public bool IsAcceptable { get; set; }
        public double KeywordCoveragePercent { get; set; }
        public string? QualityWarning { get; set; }
        public List<string> Issues { get; set; } = new();
    }

    public class ResumeQualityValidator
    {
        public virtual ValidationResult Validate(string resumeJson, List<string> jdKeywords)
        {
            var result = new ValidationResult();
            
            if (string.IsNullOrWhiteSpace(resumeJson))
            {
                result.IsAcceptable = false;
                result.Issues.Add("Resume JSON is empty.");
                return result;
            }

            // Simple keyword matching for validation
            int matched = 0;
            var resumeLower = resumeJson.ToLower();
            
            foreach (var keyword in jdKeywords)
            {
                if (resumeLower.Contains(keyword.ToLower()))
                {
                    matched++;
                }
                else
                {
                    result.Issues.Add($"Missing critical keyword: {keyword}");
                }
            }

            result.KeywordCoveragePercent = jdKeywords.Any() 
                ? (double)matched / jdKeywords.Count * 100 
                : 100;

            // Define "Acceptable" as at least 70% keyword coverage
            result.IsAcceptable = result.KeywordCoveragePercent >= 70;

            if (!result.IsAcceptable)
            {
                result.QualityWarning = $"Low keyword match ({result.KeywordCoveragePercent:F0}%). Consider adding more details to your profile.";
            }

            return result;
        }
    }
}
