using System.Security.Claims;
using FitClub.App.Data;
using FitClub.App.Models;
using FitClub.App.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Настройка подключения к PostgreSQL берётся из appsettings.json.
builder.Services.AddDbContext<FitClubDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("FitClub")));
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/index.html";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddSingleton<SubscriptionRules>();
builder.Services.AddProblemDetails();

var app = builder.Build();
app.UseExceptionHandler();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

// Вход использует демонстрационные учётные записи из конфигурации.
app.MapPost("/api/auth/login", async (LoginRequest request, HttpContext http, IConfiguration config) =>
{
    if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
        return Results.BadRequest(new { error = "Введите логин и пароль." });

    var account = config.GetSection("DemoAccounts").GetSection(request.Username);
    var password = account["Password"];
    var role = account["Role"];
    if (string.IsNullOrWhiteSpace(password) || password != request.Password || string.IsNullOrWhiteSpace(role))
        return Results.Unauthorized();

    var claims = new List<Claim> { new(ClaimTypes.Name, request.Username), new(ClaimTypes.Role, role) };
    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    return Results.Ok(new { username = request.Username, role });
});
app.MapPost("/api/auth/logout", async (HttpContext http) =>
{
    await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Ok(new { message = "Выход выполнен." });
}).RequireAuthorization();
app.MapGet("/api/auth/me", (ClaimsPrincipal user) =>
    Results.Ok(new { username = user.Identity?.Name, role = user.FindFirstValue(ClaimTypes.Role) }))
    .RequireAuthorization();

// Клиенты: список с поиском и добавление новой карточки.
app.MapGet("/api/clients", async (FitClubDbContext db, string? search) =>
{
    var query = db.Clients.AsNoTracking().AsQueryable();
    if (!string.IsNullOrWhiteSpace(search))
        query = query.Where(c => EF.Functions.ILike(c.LastName, $"%{search}%") || EF.Functions.ILike(c.FirstName, $"%{search}%"));
    return Results.Ok(await query.OrderBy(c => c.LastName).ThenBy(c => c.FirstName)
        .Select(c => new { c.ClientId, c.LastName, c.FirstName, c.MiddleName, c.Phone, c.Email, c.BirthDate, c.RegistrationDate }).ToListAsync());
}).RequireAuthorization(policy => policy.RequireRole("Admin", "Manager"));

app.MapPost("/api/clients", async (ClientInput input, FitClubDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(input.LastName) || string.IsNullOrWhiteSpace(input.FirstName) || string.IsNullOrWhiteSpace(input.Phone))
        return Results.BadRequest(new { error = "Фамилия, имя и телефон обязательны." });
    if (await db.Clients.AnyAsync(c => c.Phone == input.Phone.Trim()))
        return Results.Conflict(new { error = "Клиент с таким телефоном уже существует." });
    var client = new Client { LastName = input.LastName.Trim(), FirstName = input.FirstName.Trim(), MiddleName = Clean(input.MiddleName), Phone = input.Phone.Trim(), Email = Clean(input.Email), BirthDate = input.BirthDate, RegistrationDate = DateOnly.FromDateTime(DateTime.Today) };
    db.Clients.Add(client);
    await db.SaveChangesAsync();
    return Results.Created($"/api/clients/{client.ClientId}", new { client.ClientId });
}).RequireAuthorization(policy => policy.RequireRole("Admin", "Manager"));

// Тренеры и должности — отдельные справочники, как в структуре БД.
app.MapGet("/api/trainers", async (FitClubDbContext db) => Results.Ok(await db.Trainers.AsNoTracking()
    .Join(db.Positions, t => t.PositionId, p => p.PositionId, (t, p) => new { t.TrainerId, t.LastName, t.FirstName, t.MiddleName, t.Phone, t.Email, Position = p.PositionName }).ToListAsync()))
    .RequireAuthorization();
app.MapGet("/api/positions", async (FitClubDbContext db) => Results.Ok(await db.Positions.AsNoTracking().OrderBy(p => p.PositionName).ToListAsync())).RequireAuthorization();

// Каталог абонементов и оформление абонемента клиенту.
app.MapGet("/api/subscription-types", async (FitClubDbContext db) => Results.Ok(await db.SubscriptionTypes.AsNoTracking().OrderBy(x => x.TypeName).ToListAsync())).RequireAuthorization();
app.MapPost("/api/subscriptions", async (SubscriptionInput input, FitClubDbContext db, SubscriptionRules rules) =>
{
    if (!rules.IsValidPeriod(input.StartDate, input.EndDate)) return Results.BadRequest(new { error = "Дата окончания не может быть раньше даты начала." });
    if (!await db.Clients.AnyAsync(c => c.ClientId == input.ClientId) || !await db.SubscriptionTypes.AnyAsync(t => t.SubscriptionTypeId == input.SubscriptionTypeId))
        return Results.BadRequest(new { error = "Проверьте ID клиента и типа абонемента." });
    if (!new[] { "active", "expired", "frozen", "cancelled" }.Contains(input.Status))
        return Results.BadRequest(new { error = "Недопустимый статус абонемента." });
    var item = new Subscription { ClientId = input.ClientId, SubscriptionTypeId = input.SubscriptionTypeId, StartDate = input.StartDate, EndDate = input.EndDate, Status = input.Status };
    db.Subscriptions.Add(item);
    await db.SaveChangesAsync();
    return Results.Created($"/api/subscriptions/{item.SubscriptionId}", new { item.SubscriptionId });
}).RequireAuthorization(policy => policy.RequireRole("Admin", "Manager"));
app.MapGet("/api/subscriptions", async (FitClubDbContext db, long? clientId) =>
{
    var query = db.Subscriptions.AsNoTracking().AsQueryable();
    if (clientId.HasValue) query = query.Where(s => s.ClientId == clientId.Value);
    return Results.Ok(await query.OrderByDescending(s => s.StartDate).ToListAsync());
}).RequireAuthorization();

// Расписание групповых занятий.
app.MapGet("/api/classes", async (FitClubDbContext db, string? search, DateTimeOffset? from) =>
{
    var query = db.Classes.AsNoTracking().AsQueryable();
    if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => EF.Functions.ILike(x.ClassName, $"%{search}%"));
    if (from.HasValue) query = query.Where(x => x.StartsAt >= from.Value);
    return Results.Ok(await query.OrderBy(x => x.StartsAt).Select(x => new { x.ClassId, x.ClassName, x.StartsAt, x.DurationMinutes, x.Room, x.Capacity, x.TrainerId }).ToListAsync());
}).RequireAuthorization();
app.MapPost("/api/classes", async (ClassInput input, FitClubDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(input.ClassName) || input.DurationMinutes <= 0 || input.Capacity <= 0 || input.StartsAt == default)
        return Results.BadRequest(new { error = "Проверьте название, время, длительность и вместимость." });
    if (!await db.Trainers.AnyAsync(t => t.TrainerId == input.TrainerId)) return Results.BadRequest(new { error = "Тренер не найден." });
    var item = new FitnessClass { TrainerId = input.TrainerId, ClassName = input.ClassName.Trim(), StartsAt = input.StartsAt, DurationMinutes = input.DurationMinutes, Room = Clean(input.Room), Capacity = input.Capacity };
    db.Classes.Add(item); await db.SaveChangesAsync();
    return Results.Created($"/api/classes/{item.ClassId}", new { item.ClassId });
}).RequireAuthorization(policy => policy.RequireRole("Admin", "Manager"));
app.MapPut("/api/classes/{id:long}", async (long id, ClassInput input, FitClubDbContext db) =>
{
    var item = await db.Classes.FindAsync(id);
    if (item is null) return Results.NotFound(new { error = "Занятие не найдено." });
    if (string.IsNullOrWhiteSpace(input.ClassName) || input.DurationMinutes <= 0 || input.Capacity <= 0 || input.StartsAt == default)
        return Results.BadRequest(new { error = "Некорректные данные занятия." });
    if (!await db.Trainers.AnyAsync(t => t.TrainerId == input.TrainerId)) return Results.BadRequest(new { error = "Тренер не найден." });
    item.TrainerId = input.TrainerId; item.ClassName = input.ClassName.Trim(); item.StartsAt = input.StartsAt; item.DurationMinutes = input.DurationMinutes; item.Room = Clean(input.Room); item.Capacity = input.Capacity;
    await db.SaveChangesAsync(); return Results.Ok(new { message = "Расписание обновлено." });
}).RequireAuthorization(policy => policy.RequireRole("Admin", "Manager"));

// Запись на занятие. Клиент может записать только собственный профиль.
app.MapPost("/api/bookings", async (BookingInput input, ClaimsPrincipal user, FitClubDbContext db) =>
{
    if (input.ClientId <= 0) return Results.BadRequest(new { error = "Некорректный ID клиента." });
    if (user.IsInRole("Client") && user.Identity?.Name != $"client-{input.ClientId}") return Results.Forbid();
    var fitnessClass = await db.Classes.FindAsync(input.ClassId);
    if (fitnessClass is null) return Results.NotFound(new { error = "Занятие не найдено." });
    if (!await db.Clients.AnyAsync(c => c.ClientId == input.ClientId)) return Results.BadRequest(new { error = "Клиент не найден." });
    if (await db.Visits.AnyAsync(v => v.ClientId == input.ClientId && v.ClassId == input.ClassId)) return Results.Conflict(new { error = "Клиент уже записан на это занятие." });
    var booked = await db.Visits.CountAsync(v => v.ClassId == input.ClassId);
    if (booked >= fitnessClass.Capacity) return Results.Conflict(new { error = "Свободных мест на занятии нет." });
    var visit = new Visit { ClientId = input.ClientId, ClassId = input.ClassId, VisitedAt = fitnessClass.StartsAt, VisitType = "class" };
    db.Visits.Add(visit); await db.SaveChangesAsync();
    return Results.Created($"/api/bookings/{visit.VisitId}", new { visit.VisitId });
}).RequireAuthorization();

// История посещений и платежей доступна сотрудникам.
app.MapGet("/api/visits", async (FitClubDbContext db, long? clientId) =>
{
    var query = db.Visits.AsNoTracking().AsQueryable();
    if (clientId.HasValue) query = query.Where(v => v.ClientId == clientId.Value);
    return Results.Ok(await query.OrderByDescending(v => v.VisitedAt).ToListAsync());
}).RequireAuthorization(policy => policy.RequireRole("Admin", "Manager"));
app.MapGet("/api/payments", async (FitClubDbContext db) => Results.Ok(await db.Payments.AsNoTracking().OrderByDescending(p => p.PaidAt)
    .Select(p => new { p.PaymentId, p.ClientId, p.Amount, p.PaidAt, p.PaymentStatus, p.SubscriptionId, p.ServiceId }).ToListAsync()))
    .RequireAuthorization(policy => policy.RequireRole("Admin", "Manager"));
app.MapGet("/api/payment-methods", async (FitClubDbContext db) => Results.Ok(await db.PaymentMethods.AsNoTracking().OrderBy(x => x.MethodName).ToListAsync())).RequireAuthorization();
app.MapGet("/api/additional-services", async (FitClubDbContext db) => Results.Ok(await db.AdditionalServices.AsNoTracking().OrderBy(x => x.ServiceName).ToListAsync())).RequireAuthorization();
app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));

app.Run();

// Вспомогательный метод убирает пробелы и превращает пустую строку в null.
static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

public partial class Program { }
public record LoginRequest(string Username, string Password);
public record ClientInput(string LastName, string FirstName, string? MiddleName, string Phone, string? Email, DateOnly? BirthDate);
public record SubscriptionInput(long ClientId, long SubscriptionTypeId, DateOnly StartDate, DateOnly EndDate, string Status = "active");
public record ClassInput(long TrainerId, string ClassName, DateTimeOffset StartsAt, int DurationMinutes, string? Room, int Capacity);
public record BookingInput(long ClientId, long ClassId);
