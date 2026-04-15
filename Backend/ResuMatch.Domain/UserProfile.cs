using System;
using System.Collections.Generic;

namespace ResuMatch.Domain
{
    public class UserProfile
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string Summary { get; set; } = string.Empty;
        public List<WorkExperience> Experiences { get; set; } = new();
    }
}
