using System;

namespace ResuMatch.Domain
{
    public class User
    {
        public Guid Id { get; set; }
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;

        // Navigation — one User has at most one Profile
        public UserProfile? Profile { get; set; }
    }
}
