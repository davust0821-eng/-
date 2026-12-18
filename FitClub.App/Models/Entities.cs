namespace FitClub.App.Models;

// Классы ниже описывают таблицы базы данных. Названия свойств — C#,
// а реальные имена столбцов задаются в FitClubDbContext.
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

public class Position { public long PositionId { get; set; } public string PositionName { get; set; } = ""; public string? Description { get; set; } }
public class Trainer { public long TrainerId { get; set; } public long PositionId { get; set; } public string LastName { get; set; } = ""; public string FirstName { get; set; } = ""; public string? MiddleName { get; set; } public string? Phone { get; set; } public string? Email { get; set; } public DateOnly HireDate { get; set; } }
public class SubscriptionType { public long SubscriptionTypeId { get; set; } public string TypeName { get; set; } = ""; public int DurationDays { get; set; } public decimal Price { get; set; } public int? VisitLimit { get; set; } public string? Description { get; set; } }
public class Subscription { public long SubscriptionId { get; set; } public long ClientId { get; set; } public long SubscriptionTypeId { get; set; } public DateOnly StartDate { get; set; } public DateOnly EndDate { get; set; } public string Status { get; set; } = "active"; }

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

public class Visit { public long VisitId { get; set; } public long ClientId { get; set; } public long? SubscriptionId { get; set; } public long? ClassId { get; set; } public DateTimeOffset VisitedAt { get; set; } public string VisitType { get; set; } = "class"; }
public class PaymentMethod { public long PaymentMethodId { get; set; } public string MethodName { get; set; } = ""; }
public class AdditionalService { public long ServiceId { get; set; } public string ServiceName { get; set; } = ""; public decimal Price { get; set; } public string? Description { get; set; } }
public class Payment { public long PaymentId { get; set; } public long ClientId { get; set; } public long? SubscriptionId { get; set; } public long? ServiceId { get; set; } public long PaymentMethodId { get; set; } public DateTimeOffset PaidAt { get; set; } public decimal Amount { get; set; } public string PaymentStatus { get; set; } = "paid"; }
