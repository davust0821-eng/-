namespace FitClub.App.Services;

public class SubscriptionRules
{
    public bool IsValidPeriod(DateOnly start, DateOnly end) => end >= start;
    public bool IsValidPrice(decimal price) => price >= 0;
}
