using CatsCoffee.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

// DB
builder.Services.AddDbContext<AppDb>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

// CORS (ок для одного origin; если будет отдельный фронт на другом порту — скажи, поменяем на AllowCredentials + WithOrigins)
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(p => p
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowAnyOrigin());
});

// Auth (cookie)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(opt =>
    {
        opt.Cookie.Name = "catscoffee_auth";
        opt.SlidingExpiration = true;
        opt.ExpireTimeSpan = TimeSpan.FromDays(7);

        // если не хочешь редиректы (а хочешь 401/403 для fetch) — оставь как есть:
        opt.Events = new CookieAuthenticationEvents
        {
            OnRedirectToLogin = ctx =>
            {
                ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            },
            OnRedirectToAccessDenied = ctx =>
            {
                ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// DB seed/migrate
await DbSeeder.SeedAsync(app.Services);

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseCors();

app.UseAuthentication();
app.UseAuthorization();

// ===== API: Cats =====
app.MapGet("/api/cats", async (AppDb db) =>
{
    var cats = await db.Cats
        .OrderBy(x => x.SortOrder)
        .Select(x => new
        {
            key = x.Key,
            name = x.Name,
            img = x.ImageUrl,
            age = x.AgeText,
            color = x.Color,
            features = x.Features,
            likes = x.Likes,
            btn = "Підтримати котика >"
        })
        .ToListAsync();

    return Results.Ok(cats);
});

// ===== API: Menu =====
app.MapGet("/api/menu", async (AppDb db) =>
{
    var items = await db.MenuItems
        .OrderBy(x => x.SortOrder)
        .Select(x => new
        {
            x.Key,
            x.Name,
            x.ImageUrl,
            x.Ingredients,
            x.Price
        })
        .ToListAsync();

    return Results.Ok(items);
});

// ===== API: Auth =====
app.MapPost("/api/auth/register", async (RegisterRequest req, AppDb db) =>
{
    var login = (req.Login ?? "").Trim();
    var password = req.Password ?? "";

    if (login.Length < 3)
        return Results.BadRequest("Логін має містити щонайменше 3 символи.");

    if (password.Length < 6)
        return Results.BadRequest("Пароль має містити щонайменше 6 символів.");

    var exists = await db.Users.AnyAsync(u => u.Login == login);
    if (exists)
        return Results.Conflict("Такий логін вже зайнятий.");

    var user = new AppUser
    {
        Login = login,
        Role = UserRole.Customer,
        CreatedAtUtc = DateTime.UtcNow
    };

    var hasher = new PasswordHasher<AppUser>();
    user.PasswordHash = hasher.HashPassword(user, password);

    db.Users.Add(user);
    await db.SaveChangesAsync();

    return Results.Ok(new { id = user.Id, login = user.Login, role = user.Role.ToString() });
});

app.MapPost("/api/auth/login", async (LoginRequest req, AppDb db, HttpContext http) =>
{
    var login = (req.Login ?? "").Trim();
    var password = req.Password ?? "";

    var user = await db.Users.FirstOrDefaultAsync(u => u.Login == login);
    if (user is null)
        return Results.Unauthorized();

    var hasher = new PasswordHasher<AppUser>();
    var verify = hasher.VerifyHashedPassword(user, user.PasswordHash, password);
    if (verify == PasswordVerificationResult.Failed)
        return Results.Unauthorized();

    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new(ClaimTypes.Name, user.Login),
        new(ClaimTypes.Role, user.Role.ToString()),
    };

    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    var principal = new ClaimsPrincipal(identity);

    await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

    return Results.Ok(new { login = user.Login, role = user.Role.ToString() });
});

app.MapGet("/api/auth/me", (ClaimsPrincipal user) =>
{
    if (user?.Identity?.IsAuthenticated != true)
        return Results.Ok(new { isAuthenticated = false });

    return Results.Ok(new
    {
        isAuthenticated = true,
        login = user.Identity!.Name,
        role = user.FindFirstValue(ClaimTypes.Role)
    });
});

app.MapPost("/api/auth/logout", async (HttpContext http) =>
{
    await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Ok();
});

app.Run();

// ===== DTOs =====
record RegisterRequest(string? Login, string? Password);
record LoginRequest(string? Login, string? Password);