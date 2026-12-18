using FitClub.App.Models;
using Microsoft.EntityFrameworkCore;

namespace FitClub.App.Data;

// DbContext связывает C#-классы с таблицами PostgreSQL.
public class FitClubDbContext(DbContextOptions<FitClubDbContext> options) : DbContext(options)
{
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Position> Positions => Set<Position>();
    public DbSet<Trainer> Trainers => Set<Trainer>();
    public DbSet<SubscriptionType> SubscriptionTypes => Set<SubscriptionType>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<FitnessClass> Classes => Set<FitnessClass>();
    public DbSet<Visit> Visits => Set<Visit>();
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
    public DbSet<AdditionalService> AdditionalServices => Set<AdditionalService>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Client>(e => { e.ToTable("clients"); e.HasKey(x => x.ClientId); e.Property(x => x.ClientId).HasColumnName("client_id"); e.Property(x => x.LastName).HasColumnName("last_name"); e.Property(x => x.FirstName).HasColumnName("first_name"); e.Property(x => x.MiddleName).HasColumnName("middle_name"); e.Property(x => x.Phone).HasColumnName("phone"); e.Property(x => x.Email).HasColumnName("email"); e.Property(x => x.BirthDate).HasColumnName("birth_date"); e.Property(x => x.RegistrationDate).HasColumnName("registration_date"); });
        model.Entity<Position>(e => { e.ToTable("positions"); e.HasKey(x => x.PositionId); e.Property(x => x.PositionId).HasColumnName("position_id"); e.Property(x => x.PositionName).HasColumnName("position_name"); e.Property(x => x.Description).HasColumnName("description"); });
        model.Entity<Trainer>(e => { e.ToTable("trainers"); e.HasKey(x => x.TrainerId); e.Property(x => x.TrainerId).HasColumnName("trainer_id"); e.Property(x => x.PositionId).HasColumnName("position_id"); e.Property(x => x.LastName).HasColumnName("last_name"); e.Property(x => x.FirstName).HasColumnName("first_name"); e.Property(x => x.MiddleName).HasColumnName("middle_name"); e.Property(x => x.Phone).HasColumnName("phone"); e.Property(x => x.Email).HasColumnName("email"); e.Property(x => x.HireDate).HasColumnName("hire_date"); });
        model.Entity<SubscriptionType>(e => { e.ToTable("subscription_types"); e.HasKey(x => x.SubscriptionTypeId); e.Property(x => x.SubscriptionTypeId).HasColumnName("subscription_type_id"); e.Property(x => x.TypeName).HasColumnName("type_name"); e.Property(x => x.DurationDays).HasColumnName("duration_days"); e.Property(x => x.Price).HasColumnName("price"); e.Property(x => x.VisitLimit).HasColumnName("visit_limit"); e.Property(x => x.Description).HasColumnName("description"); });
        model.Entity<Subscription>(e => { e.ToTable("subscriptions"); e.HasKey(x => x.SubscriptionId); e.Property(x => x.SubscriptionId).HasColumnName("subscription_id"); e.Property(x => x.ClientId).HasColumnName("client_id"); e.Property(x => x.SubscriptionTypeId).HasColumnName("subscription_type_id"); e.Property(x => x.StartDate).HasColumnName("start_date"); e.Property(x => x.EndDate).HasColumnName("end_date"); e.Property(x => x.Status).HasColumnName("status"); });
        model.Entity<FitnessClass>(e => { e.ToTable("classes"); e.HasKey(x => x.ClassId); e.Property(x => x.ClassId).HasColumnName("class_id"); e.Property(x => x.TrainerId).HasColumnName("trainer_id"); e.Property(x => x.ClassName).HasColumnName("class_name"); e.Property(x => x.StartsAt).HasColumnName("starts_at"); e.Property(x => x.DurationMinutes).HasColumnName("duration_minutes"); e.Property(x => x.Room).HasColumnName("room"); e.Property(x => x.Capacity).HasColumnName("capacity"); });
        model.Entity<Visit>(e => { e.ToTable("visits"); e.HasKey(x => x.VisitId); e.Property(x => x.VisitId).HasColumnName("visit_id"); e.Property(x => x.ClientId).HasColumnName("client_id"); e.Property(x => x.SubscriptionId).HasColumnName("subscription_id"); e.Property(x => x.ClassId).HasColumnName("class_id"); e.Property(x => x.VisitedAt).HasColumnName("visited_at"); e.Property(x => x.VisitType).HasColumnName("visit_type"); });
        model.Entity<PaymentMethod>(e => { e.ToTable("payment_methods"); e.HasKey(x => x.PaymentMethodId); e.Property(x => x.PaymentMethodId).HasColumnName("payment_method_id"); e.Property(x => x.MethodName).HasColumnName("method_name"); });
        model.Entity<AdditionalService>(e => { e.ToTable("additional_services"); e.HasKey(x => x.ServiceId); e.Property(x => x.ServiceId).HasColumnName("service_id"); e.Property(x => x.ServiceName).HasColumnName("service_name"); e.Property(x => x.Price).HasColumnName("price"); e.Property(x => x.Description).HasColumnName("description"); });
        model.Entity<Payment>(e => { e.ToTable("payments"); e.HasKey(x => x.PaymentId); e.Property(x => x.PaymentId).HasColumnName("payment_id"); e.Property(x => x.ClientId).HasColumnName("client_id"); e.Property(x => x.SubscriptionId).HasColumnName("subscription_id"); e.Property(x => x.ServiceId).HasColumnName("service_id"); e.Property(x => x.PaymentMethodId).HasColumnName("payment_method_id"); e.Property(x => x.PaidAt).HasColumnName("paid_at"); e.Property(x => x.Amount).HasColumnName("amount"); e.Property(x => x.PaymentStatus).HasColumnName("payment_status"); });
    }
}
