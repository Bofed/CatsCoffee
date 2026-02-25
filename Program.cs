using Microsoft.EntityFrameworkCore;
using CatsCoffee.Models;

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

app.Run();

