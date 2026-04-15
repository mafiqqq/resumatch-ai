using System;
using System.Collections.Generic;

namespace ResuMatch.Domain
{
    public class WorkExperience
    {
        public Guid Id { get; set; }
        public string Role { get; set; } = string.Empty;
        public string Company { get; set; } = string.Empty;
        public List<string> Bullets { get; set; } = new();
    }
}
