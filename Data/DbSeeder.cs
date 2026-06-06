using Microsoft.EntityFrameworkCore;
using CatsCoffee.Models;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();

        await db.Database.MigrateAsync();

        // 2) Меню (напитки)
        var seedMenuItems = new List<MenuItem>
        {
            new() { Key = "espresso",     Name = "Еспресо",          ImageUrl = "/assets/img/espresso.jpg",    Ingredients = "Мелена кава, гаряча вода",                     Price = "35 ₴",    SortOrder = 1  },
            new() { Key = "americano",    Name = "Американо",        ImageUrl = "/assets/img/americano.jpg",   Ingredients = "Еспресо, гаряча вода",                          Price = "40 ₴",    SortOrder = 2  },
            new() { Key = "cappuccino",   Name = "Капучино",         ImageUrl = "/assets/img/capuccino.jpg",  Ingredients = "Еспресо, гаряче молоко, молочна піна",          Price = "65 ₴",    SortOrder = 3  },
            new() { Key = "latte",        Name = "Лате / Айс-лате",  ImageUrl = "/assets/img/latte.jpg",       Ingredients = "Еспресо, молоко (лід для айс)",                 Price = "70 ₴",    SortOrder = 4  },
            new() { Key = "flatWhite",    Name = "Флет-вайт",        ImageUrl = "/assets/img/flatwhite.jpg",   Ingredients = "Еспресо, молоко",                               Price = "85 ₴",    SortOrder = 5  },
            new() { Key = "lemonade",     Name = "Лимонад",          ImageUrl = "/assets/img/lemonade.jpg",    Ingredients = "Лимонад",                                       Price = "65 ₴",    SortOrder = 6  },
            new() { Key = "raf",          Name = "Раф",              ImageUrl = "/assets/img/Rafcoffe.jpg",    Ingredients = "Еспресо, вершки 15%, ванільний цукор",          Price = "95 ₴",    SortOrder = 7  },
            new() { Key = "cocoa",        Name = "Какао /XXL",       ImageUrl = "/assets/img/cacao.jpg",       Ingredients = "Какао, молоко",                                 Price = "65/95 ₴", SortOrder = 8  },
            new() { Key = "teaNatural",   Name = "Чай натуральний",  ImageUrl = "/assets/img/tea.jpg",         Ingredients = "Ягідний або трав’яний",                         Price = "75 ₴",    SortOrder = 9  },
            new() { Key = "teaBrewed",    Name = "Чай заварний",     ImageUrl = "/assets/img/teaboiled.jpg",   Ingredients = "Чай заварний",                                  Price = "50 ₴",    SortOrder = 10 },
            new() { Key = "syrupAdd",     Name = "Сироп",            ImageUrl = "/assets/img/sirops.jpg",      Ingredients = "Додаток до напою",                              Price = "10 ₴",    SortOrder = 11 },
            new() { Key = "plantMilkAdd", Name = "Молоко рослинне",  ImageUrl = "/assets/img/mil.jpg",         Ingredients = "Додаток до напою",                              Price = "30 ₴",    SortOrder = 12 }
        };

        var menuExistingKeys = await db.MenuItems.Select(x => x.Key).ToListAsync();
        var menuMissing = seedMenuItems.Where(x => !menuExistingKeys.Contains(x.Key)).ToList();

        if (menuMissing.Count > 0)
        {
            db.MenuItems.AddRange(menuMissing);
            await db.SaveChangesAsync();
        }

        // 3) Котики
        var seedCats = new List<Cat>
        {
            new() { Key="kit1", Name="Марсель",  ImageUrl="/assets/img/MarselCat.jpg", AgeText="2 роки",    Color="Білий",            Features="Цілуватись та обійматись",            Likes="Рідкі смаколики та обнімашки", SortOrder=1 },
            new() { Key="kit2", Name="Мартін",   ImageUrl="/assets/img/Мартін.jpg",    AgeText="2.5 роки",  Color="Помаранчевий",     Features="Солодкоїжка та крадій",               Likes="Легкі похлопування по спині", SortOrder=2 },
            new() { Key="kit3", Name="Чіп",      ImageUrl="/assets/img/Чіп.jpg",       AgeText="1.5 роки",  Color="Білий",            Features="Братик-близнюк Дейла",               Likes="Смаколики, гратися з мишкою", SortOrder=3 },
            new() { Key="kit4", Name="Дейл",     ImageUrl="/assets/img/Дейл.jpg",      AgeText="1.5 роки",  Color="Білий",            Features="Братик-близнюк Чіпа",                Likes="Смаколики, гратися з мишкою", SortOrder=4 },
            new() { Key="kit5", Name="Моллі",    ImageUrl="/assets/img/Моллі.jpg",     AgeText="2 роки",    Color="Сірий",            Features="Манерна киця",                        Likes="Особистий простір", SortOrder=5 },
            new() { Key="kit6", Name="Блекі",    ImageUrl="/assets/img/Блекі.jpg",     AgeText="5 років",   Color="Чорний",           Features="Всі плутають з вагітною дівчинкою",  Likes="Смачненько поїсти", SortOrder=6 },
            new() { Key="kit7", Name="Катерина", ImageUrl="/assets/img/Катерина.jpg",  AgeText="6 років",   Color="Помаранчево-біла", Features="Найсоціальніша киця",                 Likes="Сидіти на колінках у гостей", SortOrder=7 },
            new() { Key="kit8", Name="Тейлор",   ImageUrl="/assets/img/Taylor.jpg",    AgeText="2 роки",    Color="Черепашка",        Features="Дуже ніжна та ручна",                 Likes="Рідкі смаколики", SortOrder=8 },
            new() { Key="kit9", Name="Василіса", ImageUrl="/assets/img/Vasylisa.jpg",  AgeText="7 років",   Color="Полосатік",        Features="Тільки вчиться довіряти людям",       Likes="Рідкі смаколики", SortOrder=9 },
        };

        if (!await db.MemeCats.AnyAsync())
        {
            db.MemeCats.AddRange(
                new MemeCat
                {
                    Name = "Grumpy Cat",
                    ImagePath = "/assets/img/meme-cats/grumpy-cat.jpg",
                    Description = "Серйозний і трохи незадоволений котик.",
                    EmbeddingJson = ""
                },
                new MemeCat
                {
                    Name = "Crying Cat",
                    ImagePath = "/assets/img/meme-cats/dramatic-cat.jpg",
                    Description = "Драматичний котик.",
                    EmbeddingJson = ""
                },
                new MemeCat
                {
                    Name = "Business Cat",
                    ImagePath = "/assets/img/meme-cats/business-cat.jpg",
                    Description = "Діловий котик, який все контролює.",
                    EmbeddingJson = ""
                }
            );

            await db.SaveChangesAsync();
        }

        var catsExistingKeys = await db.Cats.Select(x => x.Key).ToListAsync();
        var catsMissing = seedCats.Where(x => !catsExistingKeys.Contains(x.Key)).ToList();

        if (catsMissing.Count > 0)
        {
            db.Cats.AddRange(catsMissing);
            await db.SaveChangesAsync();
        }

    }
}