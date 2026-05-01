using System;
using System.Collections.Generic;

namespace ResuMatch.Domain
{
    public class UserProfile
    {
        public Guid Id { get; set; }

        // FK → User (unique — one profile per user)
        public Guid UserId { get; set; }
        public User User { get; set; } = null!;

        public string FullName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;

        public string Summary { get; set; } = string.Empty;

        // Stored as text[] (Npgsql) / JSON (in-memory) — always read/written as a whole
        public List<string> Skills { get; set; } = new();

        // Navigation properties
        public ICollection<WorkExperience> WorkExperiences { get; set; } = new List<WorkExperience>();
        public ICollection<Education> Educations { get; set; } = new List<Education>();
    }
}
