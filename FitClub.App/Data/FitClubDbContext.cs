using FitClub.App.Models;
using Microsoft.EntityFrameworkCore;

namespace FitClub.App.Data;

public class FitClubDbContext(DbContextOptions<FitClubDbContext> options) : DbContext(options)
{
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<FitnessClass> Classes => Set<FitnessClass>();
    public DbSet<Visit> Visits => Set<Visit>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Client>(e =>
        {
            e.ToTable("clients"); e.HasKey(x => x.ClientId);
            e.Property(x => x.ClientId).HasColumnName("client_id");
            e.Property(x => x.LastName).HasColumnName("last_name");
            e.Property(x => x.FirstName).HasColumnName("first_name");
            e.Property(x => x.MiddleName).HasColumnName("middle_name");
            e.Property(x => x.Phone).HasColumnName("phone");
            e.Property(x => x.Email).HasColumnName("email");
            e.Property(x => x.BirthDate).HasColumnName("birth_date");
            e.Property(x => x.RegistrationDate).HasColumnName("registration_date");
        });
        model.Entity<FitnessClass>(e =>
        {
            e.ToTable("classes"); e.HasKey(x => x.ClassId);
            e.Property(x => x.ClassId).HasColumnName("class_id");
            e.Property(x => x.TrainerId).HasColumnName("trainer_id");
            e.Property(x => x.ClassName).HasColumnName("class_name");
            e.Property(x => x.StartsAt).HasColumnName("starts_at");
            e.Property(x => x.DurationMinutes).HasColumnName("duration_minutes");
            e.Property(x => x.Room).HasColumnName("room");
            e.Property(x => x.Capacity).HasColumnName("capacity");
        });
        model.Entity<Visit>(e =>
        {
            e.ToTable("visits"); e.HasKey(x => x.VisitId);
            e.Property(x => x.VisitId).HasColumnName("visit_id");
            e.Property(x => x.ClientId).HasColumnName("client_id");
            e.Property(x => x.SubscriptionId).HasColumnName("subscription_id");
            e.Property(x => x.ClassId).HasColumnName("class_id");
            e.Property(x => x.VisitedAt).HasColumnName("visited_at");
            e.Property(x => x.VisitType).HasColumnName("visit_type");
        });
        model.Entity<Payment>(e =>
        {
            e.ToTable("payments"); e.HasKey(x => x.PaymentId);
            e.Property(x => x.PaymentId).HasColumnName("payment_id");
            e.Property(x => x.ClientId).HasColumnName("client_id");
            e.Property(x => x.SubscriptionId).HasColumnName("subscription_id");
            e.Property(x => x.ServiceId).HasColumnName("service_id");
            e.Property(x => x.PaymentMethodId).HasColumnName("payment_method_id");
            e.Property(x => x.PaidAt).HasColumnName("paid_at");
            e.Property(x => x.Amount).HasColumnName("amount");
            e.Property(x => x.PaymentStatus).HasColumnName("payment_status");
        });
    }
}
