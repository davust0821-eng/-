using FitClub.App.Services;
using Xunit;

namespace FitClub.Tests;

public class SubscriptionRulesTests
{
    private readonly SubscriptionRules _rules = new();

    [Theory]
    [InlineData("2026-12-01", "2026-12-31", true)]
    [InlineData("2026-12-01", "2026-12-01", true)]
    [InlineData("2026-12-31", "2026-12-01", false)]
    public void PeriodValidation_Works(string start, string end, bool expected)
    {
        Assert.Equal(expected, _rules.IsValidPeriod(DateOnly.Parse(start), DateOnly.Parse(end)));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(3500, true)]
    [InlineData(-1, false)]
    public void PriceValidation_Works(decimal price, bool expected)
    {
        Assert.Equal(expected, _rules.IsValidPrice(price));
    }
}
