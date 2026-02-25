using Microsoft.EntityFrameworkCore;
using CatsCoffee.Models;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDb>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(p => p
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowAnyOrigin());
});

var app = builder.Build();


await DbSeeder.SeedAsync(app.Services); // Заполняем базу данными (если их ещё нет)

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseCors();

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


app.MapPost("/api/auth/register", async (RegisterRequest req, AppDb db) =>
{
    var login = (req.login ?? "").Trim();
    var password = req.password ?? "";

    if (login.Length < 3)
        return Results.BadRequest("Логін має містити щонайменше 3 символи.");

    if (password.Length < 6)
        return Results.BadRequest("Пароль має містити щонайменше 6 символів.");

    // Проверка на уникальность логина
    var exists = await db.Users.AnyAsync(u => u.Login == login);
    if (exists)
        return Results.Conflict("Такий логін вже зайнятий.");

    var user = new AppUser
    {
        Login = login,
        Role = UserRole.Customer,
        CreatedAtUtc = DateTime.UtcNow
    };

    // Хешируем пароль (НЕ храним пароль в чистом виде)
    var hasher = new PasswordHasher<AppUser>();
    user.PasswordHash = hasher.HashPassword(user, password);

    db.Users.Add(user);
    await db.SaveChangesAsync();

    // Можно не возвращать hash/пароль. Отдаем только безопасное.
    return Results.Ok(new { id = user.Id, login = user.Login, role = user.Role.ToString() });
});

app.Run();

record RegisterRequest(string login, string password);
