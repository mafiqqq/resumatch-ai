using System;

namespace ResuMatch.Domain
{
    public class Education
    {
        public Guid Id { get; set; }

        // FK → UserProfile
        public Guid UserProfileId { get; set; }
        public UserProfile UserProfile { get; set; } = null!;

        public string ProgrammeName { get; set; } = string.Empty;
        public string InstitutionName { get; set; } = string.Empty;

        public int StartMonth { get; set; }  // 1–12
        public int StartYear { get; set; }

        public int? EndMonth { get; set; }
        public int? EndYear { get; set; }
    }
}
