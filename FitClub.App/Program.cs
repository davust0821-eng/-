using System.Security.Claims;
using FitClub.App.Data;
using FitClub.App.Models;
using FitClub.App.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<FitClubDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("FitClub")));
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/index.html";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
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

app.MapPost("/api/auth/login", async (LoginRequest request, HttpContext http, IConfiguration config) =>
{
    if (!config.GetSection("DemoAccounts").GetChildren().Any())
        return Results.Problem("Демо-учётные записи не настроены.", statusCode: 500);

    var account = config.GetSection("DemoAccounts").GetSection(request.Username);
    var password = account["Password"];
    var role = account["Role"];
    if (string.IsNullOrWhiteSpace(password) || password != request.Password || string.IsNullOrWhiteSpace(role))
        return Results.Unauthorized();

    var claims = new List<Claim>
    {
        new(ClaimTypes.Name, request.Username),
        new(ClaimTypes.Role, role)
    };
    await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
        new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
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

app.MapGet("/api/classes", async (FitClubDbContext db, string? search, DateTimeOffset? from) =>
{
    var query = db.Classes.AsNoTracking().AsQueryable();
    if (!string.IsNullOrWhiteSpace(search))
        query = query.Where(x => EF.Functions.ILike(x.ClassName, $"%{search}%"));
    if (from.HasValue) query = query.Where(x => x.StartsAt >= from.Value);
    return Results.Ok(await query.OrderBy(x => x.StartsAt).Select(x => new
    {
        x.ClassId, x.ClassName, x.StartsAt, x.DurationMinutes, x.Room, x.Capacity, x.TrainerId
    }).ToListAsync());
}).RequireAuthorization();

app.MapPost("/api/classes", async (ClassInput input, FitClubDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(input.ClassName) || input.DurationMinutes <= 0 ||
        input.Capacity <= 0 || input.StartsAt <= DateTimeOffset.MinValue)
        return Results.BadRequest(new { error = "Проверьте название, время, длительность и вместимость." });

    var item = new FitnessClass
    {
        TrainerId = input.TrainerId, ClassName = input.ClassName.Trim(),
        StartsAt = input.StartsAt, DurationMinutes = input.DurationMinutes,
        Room = input.Room, Capacity = input.Capacity
    };
    db.Classes.Add(item);
    await db.SaveChangesAsync();
    return Results.Created($"/api/classes/{item.ClassId}", new { item.ClassId });
}).RequireAuthorization(policy => policy.RequireRole("Admin", "Manager"));

app.MapPut("/api/classes/{id:long}", async (long id, ClassInput input, FitClubDbContext db) =>
{
    var item = await db.Classes.FindAsync(id);
    if (item is null) return Results.NotFound(new { error = "Занятие не найдено." });
    if (string.IsNullOrWhiteSpace(input.ClassName) || input.DurationMinutes <= 0 || input.Capacity <= 0)
        return Results.BadRequest(new { error = "Некорректные данные занятия." });

    item.TrainerId = input.TrainerId;
    item.ClassName = input.ClassName.Trim();
    item.StartsAt = input.StartsAt;
    item.DurationMinutes = input.DurationMinutes;
    item.Room = input.Room;
    item.Capacity = input.Capacity;
    await db.SaveChangesAsync();
    return Results.Ok(new { message = "Расписание обновлено." });
}).RequireAuthorization(policy => policy.RequireRole("Admin", "Manager"));

app.MapPost("/api/bookings", async (BookingInput input, ClaimsPrincipal user, FitClubDbContext db) =>
{
    if (!long.TryParse(input.ClientId, out var clientId))
        return Results.BadRequest(new { error = "Некорректный идентификатор клиента." });

    // Client may book only for own profile; manager/admin may book for a client.
    if (user.IsInRole("Client") && user.Identity?.Name != $"client-{clientId}")
        return Results.Forbid();

    var fitnessClass = await db.Classes.FindAsync(input.ClassId);
    if (fitnessClass is null) return Results.NotFound(new { error = "Занятие не найдено." });
    var booked = await db.Visits.CountAsync(v => v.ClassId == input.ClassId);
    if (booked >= fitnessClass.Capacity)
        return Results.Conflict(new { error = "Свободных мест на занятии нет." });

    var visit = new Visit
    {
        ClientId = clientId, ClassId = input.ClassId,
        VisitedAt = fitnessClass.StartsAt, VisitType = "class"
    };
    db.Visits.Add(visit);
    await db.SaveChangesAsync();
    return Results.Created($"/api/bookings/{visit.VisitId}", new { visit.VisitId });
}).RequireAuthorization();

app.MapGet("/api/clients", async (FitClubDbContext db, string? search) =>
{
    var query = db.Clients.AsNoTracking().AsQueryable();
    if (!string.IsNullOrWhiteSpace(search))
        query = query.Where(c => EF.Functions.ILike(c.LastName, $"%{search}%") ||
                                 EF.Functions.ILike(c.FirstName, $"%{search}%"));
    return Results.Ok(await query.OrderBy(c => c.LastName).ThenBy(c => c.FirstName)
        .Select(c => new { c.ClientId, c.LastName, c.FirstName, c.Phone, c.Email }).ToListAsync());
}).RequireAuthorization(policy => policy.RequireRole("Admin", "Manager"));

app.MapGet("/api/payments", async (FitClubDbContext db) =>
    Results.Ok(await db.Payments.AsNoTracking().OrderByDescending(p => p.PaidAt)
        .Select(p => new { p.PaymentId, p.ClientId, p.Amount, p.PaidAt, p.PaymentStatus }).ToListAsync()))
    .RequireAuthorization(policy => policy.RequireRole("Admin", "Manager"));

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));
app.Run();

public partial class Program { }
public record LoginRequest(string Username, string Password);
public record ClassInput(long TrainerId, string ClassName, DateTimeOffset StartsAt, int DurationMinutes, string? Room, int Capacity);
public record BookingInput(string ClientId, long ClassId);
