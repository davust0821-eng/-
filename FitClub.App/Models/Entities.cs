namespace FitClub.App.Models;

public class Client
{
    public long ClientId { get; set; }
    public string LastName { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string? MiddleName { get; set; }
    public string Phone { get; set; } = "";
    public string? Email { get; set; }
    public DateOnly? BirthDate { get; set; }
    public DateOnly RegistrationDate { get; set; }
}

public class FitnessClass
{
    public long ClassId { get; set; }
    public long TrainerId { get; set; }
    public string ClassName { get; set; } = "";
    public DateTimeOffset StartsAt { get; set; }
    public int DurationMinutes { get; set; }
    public string? Room { get; set; }
    public int Capacity { get; set; }
}

public class Visit
{
    public long VisitId { get; set; }
    public long ClientId { get; set; }
    public long? SubscriptionId { get; set; }
    public long? ClassId { get; set; }
    public DateTimeOffset VisitedAt { get; set; }
    public string VisitType { get; set; } = "class";
}

public class Payment
{
    public long PaymentId { get; set; }
    public long ClientId { get; set; }
    public long? SubscriptionId { get; set; }
    public long? ServiceId { get; set; }
    public long PaymentMethodId { get; set; }
    public DateTimeOffset PaidAt { get; set; }
    public decimal Amount { get; set; }
    public string PaymentStatus { get; set; } = "paid";
}
