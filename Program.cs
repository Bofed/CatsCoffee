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

// CORS 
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

app.MapPost("/api/auth/register", async (CatsCoffee.Dtos.RegisterRequest req, AppDb db) =>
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

    db.UserProfiles.Add(new UserProfile { UserId = user.Id });
    await db.SaveChangesAsync();

    return Results.Ok(new { id = user.Id, login = user.Login, role = user.Role.ToString() });
});

app.MapPost("/api/auth/login", async (CatsCoffee.Dtos.LoginRequest req, AppDb db, HttpContext http) =>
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


app.MapGet("/api/profile", async (AppDb db, ClaimsPrincipal user) =>
{
    if (user.Identity?.IsAuthenticated != true)
        return Results.Unauthorized();

    var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!int.TryParse(userIdStr, out var userId))
        return Results.Unauthorized();

    var profile = await db.UserProfiles.FirstOrDefaultAsync(p => p.UserId == userId);

    // якщо профілю ще немає 
    if (profile is null)
        return Results.Ok(new CatsCoffee.Dtos.ProfileDto(null, null, null, null));

    return Results.Ok(new CatsCoffee.Dtos.ProfileDto(profile.FirstName, profile.LastName, profile.BirthDate, profile.Address));
});

app.MapPut("/api/profile", async (CatsCoffee.Dtos.ProfileDto dto, AppDb db, ClaimsPrincipal user) =>
{
    if (user.Identity?.IsAuthenticated != true)
        return Results.Unauthorized();

    var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!int.TryParse(userIdStr, out var userId))
        return Results.Unauthorized();

    var profile = await db.UserProfiles.FirstOrDefaultAsync(p => p.UserId == userId);

    if (profile is null)
    {
        profile = new UserProfile { UserId = userId };
        db.UserProfiles.Add(profile);
    }

    if (dto.FirstName?.Length > 100) return Results.BadRequest("Ім'я занадто довге.");
    if (dto.LastName?.Length > 100) return Results.BadRequest("Прізвище занадто довге.");
    if (dto.Address?.Length > 300) return Results.BadRequest("Адреса занадто довга.");

    profile.FirstName = string.IsNullOrWhiteSpace(dto.FirstName) ? null : dto.FirstName.Trim();
    profile.LastName = string.IsNullOrWhiteSpace(dto.LastName) ? null : dto.LastName.Trim();
    profile.Address = string.IsNullOrWhiteSpace(dto.Address) ? null : dto.Address.Trim();
    profile.BirthDate = dto.BirthDate;

    await db.SaveChangesAsync();
    return Results.Ok();
});


static int? GetUserId(ClaimsPrincipal user)
{
    var s = user.FindFirstValue(ClaimTypes.NameIdentifier);
    return int.TryParse(s, out var id) ? id : null;
}

app.MapPost("/api/cart/items", async (CatsCoffee.Dtos.AddToCartRequest req, AppDb db, ClaimsPrincipal user) =>
{
    if (user.Identity?.IsAuthenticated != true)
        return Results.Unauthorized();

    var userId = GetUserId(user);
    if (userId is null) return Results.Unauthorized();

    if (string.IsNullOrWhiteSpace(req.MenuItemKey))
        return Results.BadRequest("MenuItemKey is required.");

    var qty = req.Quantity <= 0 ? 1 : req.Quantity;

    var menuItem = await db.MenuItems.FirstOrDefaultAsync(x => x.Key == req.MenuItemKey);
    if (menuItem is null) return Results.NotFound("Menu item not found.");

    var cart = await db.Carts
        .Include(c => c.Items)
        .FirstOrDefaultAsync(c => c.UserId == userId.Value);

    if (cart is null)
    {
        cart = new Cart { UserId = userId.Value, UpdatedAtUtc = DateTime.UtcNow };
        db.Carts.Add(cart);
        await db.SaveChangesAsync(); 
        cart.Items = new List<CartItem>();
    }

    var existing = cart.Items.FirstOrDefault(i => i.MenuItemId == menuItem.Id);
    if (existing is null)
    {
        db.CartItems.Add(new CartItem
        {
            CartId = cart.Id,
            MenuItemId = menuItem.Id,
            Quantity = qty
        });
    }
    else
    {
        existing.Quantity += qty;
    }

    cart.UpdatedAtUtc = DateTime.UtcNow;
    await db.SaveChangesAsync();

    return Results.Ok();
});

app.MapGet("/api/cart", async (AppDb db, ClaimsPrincipal user) =>
{
    if (user.Identity?.IsAuthenticated != true)
        return Results.Unauthorized();

    var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!int.TryParse(userIdStr, out var userId))
        return Results.Unauthorized();

    var cart = await db.Carts
        .Where(c => c.UserId == userId)
        .Select(c => new
        {
            id = c.Id,
            updatedAtUtc = c.UpdatedAtUtc,
            items = c.Items.Select(i => new
            {
                id = i.Id,
                quantity = i.Quantity,
                menuItem = new
                {
                    key = i.MenuItem.Key,
                    name = i.MenuItem.Name,
                    imageUrl = i.MenuItem.ImageUrl,
                    price = i.MenuItem.Price
                }
            })
        })
        .FirstOrDefaultAsync();

    if (cart is null)
        return Results.Ok(new { id = 0, updatedAtUtc = (DateTime?)null, items = Array.Empty<object>() });

    return Results.Ok(cart);
});


static decimal ParsePriceToDecimal(string? priceText)
{
    if (string.IsNullOrWhiteSpace(priceText)) return 0m;

    var s = priceText.Replace(',', '.');
    s = new string(s.Where(ch => char.IsDigit(ch) || ch == '.').ToArray());

    return decimal.TryParse(s, System.Globalization.NumberStyles.Any,
        System.Globalization.CultureInfo.InvariantCulture, out var d)
        ? d
        : 0m;
}

static string FormatUah(decimal value)
{
    return $"{decimal.Round(value, 0)} ₴";
}



app.MapPost("/api/orders", async (CatsCoffee.Dtos.CreateOrderRequest req, AppDb db, ClaimsPrincipal user) =>
{
    if (user.Identity?.IsAuthenticated != true)
        return Results.Unauthorized();

    var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!int.TryParse(userIdStr, out var userId))
        return Results.Unauthorized();

    // минимальная валидация
    if (string.IsNullOrWhiteSpace(req.FullName) || req.FullName.Trim().Length < 2)
        return Results.BadRequest("Вкажіть імʼя та прізвище.");

    if (string.IsNullOrWhiteSpace(req.Phone) || req.Phone.Trim().Length < 7)
        return Results.BadRequest("Вкажіть номер телефону.");

    var deliveryType = (req.DeliveryType ?? "pickup").Trim().ToLowerInvariant();
    if (deliveryType is not ("pickup" or "delivery"))
        return Results.BadRequest("Невірний спосіб отримання.");

    if (deliveryType == "delivery" && string.IsNullOrWhiteSpace(req.Address))
        return Results.BadRequest("Для доставки вкажіть адресу.");

    var cart = await db.Carts
        .Include(c => c.Items)
            .ThenInclude(i => i.MenuItem)
        .FirstOrDefaultAsync(c => c.UserId == userId);

    if (cart is null || cart.Items.Count == 0)
        return Results.BadRequest("Кошик порожній.");

    var order = new Order
    {
        UserId = userId,
        Status = OrderStatus.Created,
        CreatedAtUtc = DateTime.UtcNow,
        TotalPriceText = "",
        Items = new List<OrderItem>()
    };

    decimal total = 0m;

    foreach (var ci in cart.Items)
    {
        var mi = ci.MenuItem;
        var unit = ParsePriceToDecimal(mi.Price);
        total += unit * ci.Quantity;

        order.Items.Add(new OrderItem
        {
            MenuItemId = mi.Id,
            Quantity = ci.Quantity,
            NameSnapshot = mi.Name ?? "",
            UnitPriceTextSnapshot = mi.Price ?? ""
        });
    }

    order.TotalPriceText = FormatUah(total);

    db.Orders.Add(order);

    // очистка корзины
    db.CartItems.RemoveRange(cart.Items);
    cart.UpdatedAtUtc = DateTime.UtcNow;

    await db.SaveChangesAsync();

    return Results.Ok(new { orderId = order.Id, totalPriceText = order.TotalPriceText });
});

app.MapGet("/api/my/orders", async (AppDb db, ClaimsPrincipal user) =>
{
    if (user.Identity?.IsAuthenticated != true)
        return Results.Unauthorized();

    var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!int.TryParse(userIdStr, out var userId))
        return Results.Unauthorized();

    var orders = await db.Orders
        .Where(o => o.UserId == userId)
        .OrderByDescending(o => o.CreatedAtUtc)
        .Select(o => new
        {
            id = o.Id,
            status = o.Status.ToString(),
            createdAtUtc = o.CreatedAtUtc,
            totalPriceText = o.TotalPriceText,
            items = o.Items.Select(oi => new
            {
                id = oi.Id,
                quantity = oi.Quantity,
                name = oi.NameSnapshot,
                unitPriceText = oi.UnitPriceTextSnapshot,
                // если хочешь показывать картинку — можно подтянуть через MenuItem:
                // imageUrl = oi.MenuItem.ImageUrl
            })
        })
        .ToListAsync();

    return Results.Ok(new { orders });
});

app.MapPost("/api/auth/change-password", async (CatsCoffee.Dtos.ChangePasswordRequest req, AppDb db, ClaimsPrincipal user) =>
{
    if (user.Identity?.IsAuthenticated != true)
        return Results.Unauthorized();

    var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!int.TryParse(userIdStr, out var userId))
        return Results.Unauthorized();

    var oldPassword = (req.OldPassword ?? "").Trim();
    var newPassword = (req.NewPassword ?? "").Trim();

    if (newPassword.Length < 6)
        return Results.BadRequest("Новий пароль має бути мінімум 6 символів.");

    var u = await db.Users.FirstOrDefaultAsync(x => x.Id == userId);
    if (u is null)
        return Results.Unauthorized();

    var hasher = new PasswordHasher<AppUser>();
    var verify = hasher.VerifyHashedPassword(u, u.PasswordHash, oldPassword);
    if (verify == PasswordVerificationResult.Failed)
        return Results.BadRequest("Старий пароль невірний.");

    u.PasswordHash = hasher.HashPassword(u, newPassword);
    await db.SaveChangesAsync();

    return Results.Ok();
});

app.Run();

