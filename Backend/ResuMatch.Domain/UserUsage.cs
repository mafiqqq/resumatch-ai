namespace ResuMatch.Domain
{
    public class UserUsage
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid UserId { get; set; }
        public DateOnly Date { get; set; }
        public int GenerationCount { get; set; } = 0;
        public int TokensUsed { get; set; } = 0;

        // Navigation property — EF Core uses this for the FK relationship
        public User User { get; set; } = null!;
    }
}