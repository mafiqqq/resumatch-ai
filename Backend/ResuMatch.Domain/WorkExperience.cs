using System;
using System.Collections.Generic;

namespace ResuMatch.Domain
{
    public class WorkExperience
    {
        public Guid Id { get; set; }

        // FK → UserProfile
        public Guid UserProfileId { get; set; }
        public UserProfile UserProfile { get; set; } = null!;

        public string JobTitle { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;

        // Stored as text[] (Npgsql) — agent always reads bullet points as a whole block
        public List<string> BulletPoints { get; set; } = new();

        public int StartMonth { get; set; }  // 1–12
        public int StartYear { get; set; }

        public int? EndMonth { get; set; }   // null when IsCurrent = true
        public int? EndYear { get; set; }

        public bool IsCurrent { get; set; }
    }
}
