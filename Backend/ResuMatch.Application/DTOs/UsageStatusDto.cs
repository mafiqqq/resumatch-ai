namespace ResuMatch.Application.DTOs
{
    public record UsageStatusDto(
        int GenerationCount,
        int DailyLimit,
        int Remaining,
        bool ResetsAtUtcMidnight
    );
}
