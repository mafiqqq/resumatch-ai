using FluentAssertions;
using ResuMatch.Domain;
using Xunit;

namespace Resumatch.Tests.Unit.Domain;

public class UserUsageTests
{
    // Test 1: Understand the entity itself
    [Fact]
    public void UserUsage_DefaultGenerationCount_ShouldBeZero()
    {
        var usage = new UserUsage();
        usage.GenerationCount.Should().Be(0);
    }

    // Test 2: The date IS the reset key - verify understanding
    [Fact]
    public void UserUsage_Date_ShouldBeCalendarDayNotDateTime()
    {
        var usage = new UserUsage { Date = DateOnly.FromDateTime(DateTime.UtcNow)};
        // DateOnly has no time component - this is the reset mechanism
        usage.Date.Should().Be(DateOnly.FromDateTime(DateTime.UtcNow));
    }

    // Test 3: TokensUsed starts at zero (reserved for future)
    [Fact]
    public void UserUsage_DefaultTokensUsed_ShouldBeZero()
    {
        var usage = new UserUsage();
        usage.TokensUsed.Should().Be(0);
    }
}