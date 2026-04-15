using System;

namespace ResuMatch.Domain
{
    public class JobApplication
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string JobDescription { get; set; } = string.Empty;
        public string TailoredResumeJson { get; set; } = string.Empty;
        public string CoverLetter { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
