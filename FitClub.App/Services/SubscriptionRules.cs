namespace FitClub.App.Services;

// Простые бизнес-правила вынесены отдельно, чтобы их можно было проверить тестами.
public class SubscriptionRules
{
    public bool IsValidPeriod(DateOnly start, DateOnly end) => end >= start;
    public bool IsValidPrice(decimal price) => price >= 0;
    public bool IsValidPaymentAmount(decimal amount) => amount > 0;
    public bool IsValidVisitLimit(int? limit) => limit is null || limit > 0;
}
