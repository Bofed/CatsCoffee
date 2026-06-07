using CatsCoffee.Models;
using CatsCoffee.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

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

builder.Services.AddSingleton<ClipService>();

var app = builder.Build();

// DB seed/migrate
await DbSeeder.SeedAsync(app.Services);

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseCors();

app.UseAuthentication();
app.UseAuthorization();

// Приклад мінімал АРІ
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
app.MapPost("/api/auth/register", async (CatsCoffee.Dtos.RegisterRequest req, AppDb db) =>
{
    var login = (req.Login ?? "").Trim();
    var email = (req.Email ?? "").Trim().ToLowerInvariant();
    var password = req.Password ?? "";

    if (login.Length < 3)
        return Results.BadRequest("Логін має містити щонайменше 3 символи.");

    if (string.IsNullOrWhiteSpace(email) || !email.Contains("@") || !email.Contains("."))
        return Results.BadRequest("Введіть коректну email-адресу.");

    if (password.Length < 6)
        return Results.BadRequest("Пароль має містити щонайменше 6 символів.");

    var loginExists = await db.Users.AnyAsync(u => u.Login == login);
    if (loginExists)
        return Results.Conflict("login");

    var emailExists = await db.Users.AnyAsync(u => u.Email == email);
    if (emailExists)
        return Results.Conflict("email");

    var user = new AppUser
    {
        Login = login,
        Email = email,
        Role = UserRole.Customer,
        CreatedAtUtc = DateTime.UtcNow
    };

    var hasher = new PasswordHasher<AppUser>();
    user.PasswordHash = hasher.HashPassword(user, password);

    db.Users.Add(user);
    await db.SaveChangesAsync();

    db.UserProfiles.Add(new UserProfile { UserId = user.Id });
    await db.SaveChangesAsync();

    return Results.Ok(new
    {
        id = user.Id,
        login = user.Login,
        email = user.Email,
        role = user.Role.ToString()
    });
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

    var appUser = await db.Users.FirstOrDefaultAsync(u => u.Id == userId);
    if (appUser is null)
        return Results.Unauthorized();

    var profile = await db.UserProfiles.FirstOrDefaultAsync(p => p.UserId == userId);

    if (profile is null)
        return Results.Ok(new CatsCoffee.Dtos.ProfileDto(
            appUser.Email,
            null,
            null,
            null,
            null
        ));

    return Results.Ok(new CatsCoffee.Dtos.ProfileDto(
        appUser.Email,
        profile.FirstName,
        profile.LastName,
        profile.BirthDate,
        profile.Address
    ));
});
app.MapPut("/api/profile", async (CatsCoffee.Dtos.ProfileDto dto, AppDb db, ClaimsPrincipal user) =>
{
    if (user.Identity?.IsAuthenticated != true)
        return Results.Unauthorized();

    var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!int.TryParse(userIdStr, out var userId))
        return Results.Unauthorized();

    var appUser = await db.Users.FirstOrDefaultAsync(u => u.Id == userId);
    if (appUser is null)
        return Results.Unauthorized();

    var email = (dto.Email ?? "").Trim().ToLowerInvariant();

    if (string.IsNullOrWhiteSpace(email) || !email.Contains("@") || !email.Contains("."))
        return Results.BadRequest("Введіть коректну email-адресу.");

    if (email.Length > 200)
        return Results.BadRequest("Email занадто довгий.");

    var emailExists = await db.Users.AnyAsync(u => u.Email == email && u.Id != userId);
    if (emailExists)
        return Results.Conflict("Така пошта вже використовується.");

    var profile = await db.UserProfiles.FirstOrDefaultAsync(p => p.UserId == userId);

    if (profile is null)
    {
        profile = new UserProfile { UserId = userId };
        db.UserProfiles.Add(profile);
    }

    if (dto.FirstName?.Length > 100) return Results.BadRequest("Ім'я занадто довге.");
    if (dto.LastName?.Length > 100) return Results.BadRequest("Прізвище занадто довге.");
    if (dto.Address?.Length > 300) return Results.BadRequest("Адреса занадто довга.");

    appUser.Email = email;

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
        .Include(c => c.Items)
        .ThenInclude(i => i.MenuItem)
        .Where(c => c.UserId == userId)
        .FirstOrDefaultAsync();

    if (cart is null)
        return Results.Ok(new { id = 0, updatedAtUtc = (DateTime?)null, items = Array.Empty<object>() });

    var dto = new
    {
        id = cart.Id,
        updatedAtUtc = cart.UpdatedAtUtc,
        items = cart.Items
            .OrderBy(i => i.Id)
            .Select(i => new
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
    };

    return Results.Ok(dto);
});

app.MapPatch("/api/cart/items/{cartItemId:int}", async (int cartItemId, int delta, AppDb db, ClaimsPrincipal user) =>
{
    if (user.Identity?.IsAuthenticated != true)
        return Results.Unauthorized();

    if (delta == 0) return Results.BadRequest("delta must be non-zero.");

    var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!int.TryParse(userIdStr, out var userId))
        return Results.Unauthorized();

    var item = await db.CartItems
        .Join(db.Carts,
            i => i.CartId,
            c => c.Id,
            (i, c) => new { Item = i, CartUserId = c.UserId })
        .Where(x => x.Item.Id == cartItemId && x.CartUserId == userId)
        .Select(x => x.Item)
        .FirstOrDefaultAsync();

    if (item is null) return Results.NotFound();

    item.Quantity += delta;

    if (item.Quantity <= 0)
        db.CartItems.Remove(item);

    await db.SaveChangesAsync();
    return Results.Ok();
});

app.MapDelete("/api/cart/items/{cartItemId:int}", async (int cartItemId, AppDb db, ClaimsPrincipal user) =>
{
    if (user.Identity?.IsAuthenticated != true)
        return Results.Unauthorized();

    var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!int.TryParse(userIdStr, out var userId))
        return Results.Unauthorized();

    var item = await db.CartItems
        .Join(db.Carts,
            i => i.CartId,
            c => c.Id,
            (i, c) => new { Item = i, CartUserId = c.UserId })
        .Where(x => x.Item.Id == cartItemId && x.CartUserId == userId)
        .Select(x => x.Item)
        .FirstOrDefaultAsync();

    if (item is null) return Results.NotFound();

    db.CartItems.Remove(item);
    await db.SaveChangesAsync();
    return Results.Ok();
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

            })
        })
        .ToListAsync();

    return Results.Ok(new { orders });
});

app.MapGet("/api/ping", () => Results.Ok("pong"));


app.MapDelete("/api/my/orders/completed", async (AppDb db, ClaimsPrincipal user) =>
{
    if (user.Identity?.IsAuthenticated != true)
        return Results.Unauthorized();

    var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!int.TryParse(userIdStr, out var userId))
        return Results.Unauthorized();

    // удаляем только "завершённые" (не Created, не Paid)
    var toDelete = await db.Orders
        .Where(o => o.UserId == userId &&
                    (o.Status == OrderStatus.Completed || o.Status == OrderStatus.Cancelled))
        .ToListAsync();

    if (toDelete.Count == 0)
        return Results.Ok(new { deleted = 0 });

    db.Orders.RemoveRange(toDelete);
    await db.SaveChangesAsync();

    return Results.Ok(new { deleted = toDelete.Count });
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




app.MapGet("/api/cafe-locations/active", async (AppDb db) =>
{
    var loc = await db.CafeLocations
        .OrderBy(x => x.SortOrder)
        .Select(x => new
        {
            x.Id,
            x.Key,
            x.Name,
            x.Address,
            lat = x.Latitude,
            lon = x.Longitude
        })
        .FirstOrDefaultAsync();

    return loc is null
        ? Results.NotFound("CafeLocations is empty")
        : Results.Ok(loc);
});

app.MapGet("/api/cafe-locations/by-key/{key}", async (string key, AppDb db) =>
{
    var loc = await db.CafeLocations
        .Where(x => x.Key == key)
        .Select(x => new
        {
            x.Id,
            x.Key,
            x.Name,
            x.Address,
            lat = x.Latitude,
            lon = x.Longitude
        })
        .FirstOrDefaultAsync();

    return loc is null ? Results.NotFound() : Results.Ok(loc);
});


app.MapGet("/api/my/bookings", async (AppDb db, ClaimsPrincipal user) =>
{
    if (user.Identity?.IsAuthenticated != true)
        return Results.Unauthorized();

    var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!int.TryParse(userIdStr, out var userId))
        return Results.Unauthorized();

    var bookings = await db.Bookings
        .Where(b => b.UserId == userId)
        .OrderByDescending(b => b.CreatedAtUtc)
        .Select(b => new
        {
            id = b.Id,
            status = b.Status.ToString(),
            createdAtUtc = b.CreatedAtUtc,
            startAtUtc = b.StartAtUtc,
            durationMinutes = b.DurationMinutes,
            guestsCount = b.GuestsCount,
            notes = b.Notes,
            cafe = new
            {
                id = b.CafeLocation.Id,
                name = b.CafeLocation.Name,
                address = b.CafeLocation.Address
            }
        })
        .ToListAsync();

    return Results.Ok(new { bookings });
});

app.MapPost("/api/my/bookings", async (CatsCoffee.Dtos.CreateBookingRequest req, AppDb db, ClaimsPrincipal user) =>
{
    if (user.Identity?.IsAuthenticated != true)
        return Results.Unauthorized();

    var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!int.TryParse(userIdStr, out var userId))
        return Results.Unauthorized();

    if (req.CafeLocationId <= 0) return Results.BadRequest("CafeLocationId is required.");
    if (req.DurationMinutes <= 0 || req.DurationMinutes > 8 * 60) return Results.BadRequest("Invalid duration.");
    if (req.GuestsCount <= 0 || req.GuestsCount > 20) return Results.BadRequest("Invalid guests count.");
    if (req.StartAtUtc == default) return Results.BadRequest("StartAtUtc is required.");

    var locExists = await db.CafeLocations.AnyAsync(x => x.Id == req.CafeLocationId);
    if (!locExists) return Results.NotFound("Cafe location not found.");

    if (req.StartAtUtc <= DateTime.UtcNow)
        return Results.BadRequest("Start time must be in the future.");
    var b = new Booking
    {
        UserId = userId,
        CafeLocationId = req.CafeLocationId,
        StartAtUtc = req.StartAtUtc,
        DurationMinutes = req.DurationMinutes,
        GuestsCount = req.GuestsCount,
        Notes = req.Notes,
        Status = BookingStatus.Created,
        CreatedAtUtc = DateTime.UtcNow
    };

    db.Bookings.Add(b);
    await db.SaveChangesAsync();

    return Results.Ok(new { id = b.Id });
});

app.MapPost("/api/my/bookings/{id:int}/cancel", async (int id, AppDb db, ClaimsPrincipal user) =>
{
    if (user.Identity?.IsAuthenticated != true)
        return Results.Unauthorized();

    var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!int.TryParse(userIdStr, out var userId))
        return Results.Unauthorized();

    var b = await db.Bookings.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);
    if (b is null) return Results.NotFound();

    if (b.Status == BookingStatus.Cancelled || b.Status == BookingStatus.Completed)
        return Results.BadRequest("Booking cannot be cancelled.");

    b.Status = BookingStatus.Cancelled;
    await db.SaveChangesAsync();
    return Results.Ok();
});

app.MapDelete("/api/my/bookings/finished", async (AppDb db, ClaimsPrincipal user) =>
{
    if (user.Identity?.IsAuthenticated != true)
        return Results.Unauthorized();

    var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!int.TryParse(userIdStr, out var userId))
        return Results.Unauthorized();

    var toDelete = await db.Bookings
        .Where(b => b.UserId == userId &&
                    (b.Status == BookingStatus.Completed || b.Status == BookingStatus.Cancelled))
        .ToListAsync();

    if (toDelete.Count == 0)
        return Results.Ok(new { deleted = 0 });

    db.Bookings.RemoveRange(toDelete);
    await db.SaveChangesAsync();

    return Results.Ok(new { deleted = toDelete.Count });
});


app.MapGet("/api/cats/{catKey}/posts", async (string catKey, AppDb db) =>
{
    catKey = (catKey ?? "").Trim();
    if (string.IsNullOrWhiteSpace(catKey)) return Results.BadRequest("catKey is required.");

    var cat = await db.Cats.FirstOrDefaultAsync(c => c.Key == catKey);
    if (cat is null) return Results.NotFound("Cat not found.");

    var posts = await db.CatPosts
        .Where(p => p.CatId == cat.Id && !p.IsDeleted)
        .OrderByDescending(p => p.CreatedAtUtc)
        .Select(p => new
        {
            id = p.Id,
            title = p.Title,
            createdAtUtc = p.CreatedAtUtc,
            authorLogin = p.User.Login,
            commentsCount = db.CatPostComments.Count(c => c.PostId == p.Id && !c.IsDeleted)
        })
        .ToListAsync();

    return Results.Ok(new { catKey = cat.Key, posts });
});

app.MapPost("/api/cats/{catKey}/posts", async (string catKey, CatsCoffee.Dtos.CreateCatPostRequest req, AppDb db, ClaimsPrincipal user) =>
{
    if (user.Identity?.IsAuthenticated != true) return Results.Unauthorized();

    var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!int.TryParse(userIdStr, out var userId)) return Results.Unauthorized();

    catKey = (catKey ?? "").Trim();
    if (string.IsNullOrWhiteSpace(catKey)) return Results.BadRequest("catKey is required.");

    if (string.IsNullOrWhiteSpace(req.Title) || req.Title.Length > 120)
        return Results.BadRequest("Title is required (max 120).");

    if (string.IsNullOrWhiteSpace(req.Text) || req.Text.Length > 2000)
        return Results.BadRequest("Text is required (max 2000).");

    var cat = await db.Cats.FirstOrDefaultAsync(c => c.Key == catKey);
    if (cat is null) return Results.NotFound("Cat not found.");

    var post = new CatsCoffee.Models.CatPost
    {
        CatId = cat.Id,
        UserId = userId,
        Title = req.Title.Trim(),
        Text = req.Text.Trim(),
        CreatedAtUtc = DateTime.UtcNow
    };

    db.CatPosts.Add(post);
    await db.SaveChangesAsync();

    return Results.Ok(new { id = post.Id });
});

app.MapGet("/api/cat-posts/{postId:int}", async (int postId, AppDb db) =>
{
    var post = await db.CatPosts
        .Where(p => p.Id == postId && !p.IsDeleted)
        .Select(p => new
        {
            id = p.Id,
            title = p.Title,
            text = p.Text,
            createdAtUtc = p.CreatedAtUtc,
            authorLogin = p.User.Login,
            catKey = p.Cat.Key
        })
        .FirstOrDefaultAsync();

    if (post is null) return Results.NotFound();

    var comments = await db.CatPostComments
        .Where(c => c.PostId == postId && !c.IsDeleted)
        .OrderBy(c => c.CreatedAtUtc)
        .Select(c => new
        {
            id = c.Id,
            text = c.Text,
            createdAtUtc = c.CreatedAtUtc,
            authorLogin = c.User.Login
        })
        .ToListAsync();

    return Results.Ok(new { post, comments });
});

app.MapPost("/api/cat-posts/{postId:int}/comments", async (int postId, CatsCoffee.Dtos.CreateCatPostCommentRequest req, AppDb db, ClaimsPrincipal user) =>
{
    if (user.Identity?.IsAuthenticated != true) return Results.Unauthorized();

    var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!int.TryParse(userIdStr, out var userId)) return Results.Unauthorized();

    if (string.IsNullOrWhiteSpace(req.Text) || req.Text.Length > 800)
        return Results.BadRequest("Text is required (max 800).");

    var postExists = await db.CatPosts.AnyAsync(p => p.Id == postId && !p.IsDeleted);
    if (!postExists) return Results.NotFound("Post not found.");

    var c = new CatsCoffee.Models.CatPostComment
    {
        PostId = postId,
        UserId = userId,
        Text = req.Text.Trim(),
        CreatedAtUtc = DateTime.UtcNow
    };

    db.CatPostComments.Add(c);
    await db.SaveChangesAsync();

    return Results.Ok(new { id = c.Id });
});

app.MapDelete("/api/cat-posts/{postId:int}", async (
    int postId,
    AppDb db,
    ClaimsPrincipal user) =>
{
    if (user.Identity?.IsAuthenticated != true)
        return Results.Unauthorized();

    var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!int.TryParse(userIdStr, out var userId))
        return Results.Unauthorized();

    var currentUser = await db.Users.FirstOrDefaultAsync(u => u.Id == userId);
    if (currentUser is null)
        return Results.Unauthorized();

    var post = await db.CatPosts.FirstOrDefaultAsync(p => p.Id == postId && !p.IsDeleted);
    if (post is null)
        return Results.NotFound();

    var canDelete = post.UserId == userId
                    || currentUser.Role == UserRole.Employee
                    || currentUser.Role == UserRole.Admin;

    if (!canDelete)
        return Results.Forbid();

    post.IsDeleted = true;
    post.DeletedAtUtc = DateTime.UtcNow;

    var comments = await db.CatPostComments
        .Where(c => c.PostId == postId && !c.IsDeleted)
        .ToListAsync();

    foreach (var comment in comments)
    {
        comment.IsDeleted = true;
        comment.DeletedAtUtc = DateTime.UtcNow;
    }

    await db.SaveChangesAsync();

    return Results.Ok();
});

app.MapDelete("/api/cat-post-comments/{commentId:int}", async (
    int commentId,
    AppDb db,
    ClaimsPrincipal user) =>
{
    if (user.Identity?.IsAuthenticated != true)
        return Results.Unauthorized();

    var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!int.TryParse(userIdStr, out var userId))
        return Results.Unauthorized();

    var currentUser = await db.Users.FirstOrDefaultAsync(u => u.Id == userId);
    if (currentUser is null)
        return Results.Unauthorized();

    var comment = await db.CatPostComments
        .FirstOrDefaultAsync(c => c.Id == commentId && !c.IsDeleted);

    if (comment is null)
        return Results.NotFound();

    var canDelete = comment.UserId == userId
                    || currentUser.Role == UserRole.Employee
                    || currentUser.Role == UserRole.Admin;

    if (!canDelete)
        return Results.Forbid();

    comment.IsDeleted = true;
    comment.DeletedAtUtc = DateTime.UtcNow;

    await db.SaveChangesAsync();

    return Results.Ok();
});
app.MapPost("/api/auth/forgot-password", async (
    CatsCoffee.Dtos.ForgotPasswordRequest req,
    AppDb db,
    IConfiguration config) =>
{
    var email = (req.Email ?? "").Trim().ToLowerInvariant();

    if (string.IsNullOrWhiteSpace(email) || !email.Contains("@") || !email.Contains("."))
        return Results.BadRequest("Введіть коректну email-адресу.");

    var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);

    if (user is null)
        return Results.Ok();

    var code = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
    var codeHash = HashToken(code);

    var oldTokens = await db.PasswordResetTokens
        .Where(t => t.UserId == user.Id && !t.IsUsed)
        .ToListAsync();

    foreach (var t in oldTokens)
    {
        t.IsUsed = true;
        t.UsedAtUtc = DateTime.UtcNow;
    }

    db.PasswordResetTokens.Add(new PasswordResetToken
    {
        UserId = user.Id,
        TokenHash = codeHash,
        CreatedAtUtc = DateTime.UtcNow,
        ExpiresAtUtc = DateTime.UtcNow.AddMinutes(10),
        IsUsed = false
    });

    await db.SaveChangesAsync();

    try
    {
        await SendPasswordResetEmailAsync(config, email, code);
    }
    catch (Exception ex)
    {
        Console.WriteLine(ex);
        return Results.Problem(ex.Message);
    }

    return Results.Ok();
});

app.MapPost("/api/auth/reset-password", async (
    CatsCoffee.Dtos.ResetPasswordRequest req,
    AppDb db) =>
{
    var email = (req.Email ?? "").Trim().ToLowerInvariant();
    var code = (req.Code ?? "").Trim();
    var newPassword = req.NewPassword ?? "";

    if (newPassword.Length < 6)
        return Results.BadRequest("Пароль має містити щонайменше 6 символів.");

    var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
    if (user is null)
        return Results.BadRequest("Невірний код або email.");

    var codeHash = HashToken(code);

    var token = await db.PasswordResetTokens
        .Where(t =>
            t.UserId == user.Id &&
            t.TokenHash == codeHash &&
            !t.IsUsed &&
            t.ExpiresAtUtc > DateTime.UtcNow)
        .OrderByDescending(t => t.CreatedAtUtc)
        .FirstOrDefaultAsync();

    if (token is null)
        return Results.BadRequest("Невірний або прострочений код.");

    var hasher = new PasswordHasher<AppUser>();
    user.PasswordHash = hasher.HashPassword(user, newPassword);

    token.IsUsed = true;
    token.UsedAtUtc = DateTime.UtcNow;

    await db.SaveChangesAsync();

    return Results.Ok();
});

static async Task SendPasswordResetEmailAsync(IConfiguration config, string toEmail, string code)
{
    var host = config["Smtp:Host"];
    var port = int.Parse(config["Smtp:Port"] ?? "587");
    var user = config["Smtp:User"];
    var pass = config["Smtp:Password"];
    var from = config["Smtp:From"] ?? user;

    using var client = new System.Net.Mail.SmtpClient(host, port)
    {
        EnableSsl = true,
        Credentials = new System.Net.NetworkCredential(user, pass)
    };

    using var message = new System.Net.Mail.MailMessage
    {
        From = new System.Net.Mail.MailAddress(from!, "Cats & Coffee"),
        Subject = "Код відновлення паролю — Cats & Coffee",
        Body = $"""
        Ваш код для відновлення паролю:

        {code}

        Код дійсний 10 хвилин.

        Якщо ви не запитували відновлення паролю, просто проігноруйте цей лист.
        """,
        IsBodyHtml = false
    };

    message.To.Add(toEmail);

    await client.SendMailAsync(message);
}

static string HashToken(string token)
{
    var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
    return Convert.ToHexString(bytes);
}

app.MapGet("/api/meme-cats", async (AppDb db) =>
{
    var cats = await db.MemeCats
        .Select(c => new
        {
            c.Id,
            c.Name,
            c.ImagePath,
            c.Description
        })
        .ToListAsync();

    return Results.Ok(cats);
});

app.MapPost("/api/meme-cats/match", async (
    HttpRequest request,
    IWebHostEnvironment env,
    AppDb db,
    ClipService clip) =>
{
    var form = await request.ReadFormAsync();
    var file = form.Files.GetFile("photo");

    if (file is null || file.Length == 0)
        return Results.BadRequest("Фото не знайдено.");

    await using var userStream = file.OpenReadStream();
    var userEmbedding = clip.GetImageEmbedding(userStream);

    var cats = await db.MemeCats.ToListAsync();

    if (cats.Count == 0)
        return Results.NotFound("Мемних котиків ще немає.");

    MemeCat? bestCat = null;
    float bestScore = -1;

    foreach (var cat in cats)
    {
        var relativePath = cat.ImagePath.TrimStart('/').Replace("/", Path.DirectorySeparatorChar.ToString());

        var fullPath = Path.Combine(env.WebRootPath, relativePath);

        if (!File.Exists(fullPath))
            continue;

        var catEmbedding =
            System.Text.Json.JsonSerializer.Deserialize<float[]>(
                cat.EmbeddingJson);

        if (catEmbedding is null)
            continue;

        var score = ClipService.CosineSimilarity(
            userEmbedding,
            catEmbedding);

        if (score > bestScore)
        {
            bestScore = score;
            bestCat = cat;
        }
    }

    if (bestCat is null)
        return Results.NotFound("Не вдалося знайти зображення котиків.");

    return Results.Ok(new
    {
        id = bestCat.Id,
        name = bestCat.Name,
        imagePath = bestCat.ImagePath,
        description = bestCat.Description,
        similarity = Math.Round(bestScore * 100, 1)
    });
});

app.MapGet("/api/clip-test", (ClipService clip) =>
{
    return Results.Ok(clip.Test());
});

app.MapPost("/api/clip-image-test", async (
    HttpRequest request,
    ClipService clip) =>
{
    var form = await request.ReadFormAsync();
    var file = form.Files.GetFile("photo");

    if (file is null || file.Length == 0)
        return Results.BadRequest("Фото не знайдено.");

    await using var stream = file.OpenReadStream();
    var embedding = clip.GetImageEmbedding(stream);

    return Results.Ok(new
    {
        length = embedding.Length,
        firstValues = embedding.Take(5)
    });
});

app.MapPost("/api/meme-cats/rebuild-embeddings", async (
    AppDb db,
    IWebHostEnvironment env,
    ClipService clip) =>
{
    var cats = await db.MemeCats.ToListAsync();

    foreach (var cat in cats)
    {
        var relativePath = cat.ImagePath
            .TrimStart('/')
            .Replace("/", Path.DirectorySeparatorChar.ToString());

        var fullPath = Path.Combine(env.WebRootPath, relativePath);

        if (!File.Exists(fullPath))
            continue;

        await using var stream = File.OpenRead(fullPath);
        var embedding = clip.GetImageEmbedding(stream);

        cat.EmbeddingJson = System.Text.Json.JsonSerializer.Serialize(embedding);
    }

    await db.SaveChangesAsync();

    return Results.Ok(new
    {
        updated = cats.Count
    });
});

app.MapPost("/api/meme-cats/import-from-folder", async (
    AppDb db,
    IWebHostEnvironment env) =>
{
    var folder = Path.Combine(env.WebRootPath, "assets", "img", "meme-cats");

    if (!Directory.Exists(folder))
        return Results.NotFound("Папку meme-cats не знайдено.");

    var files = Directory.GetFiles(folder)
        .Where(f =>
            f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
            f.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ||
            f.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
            f.EndsWith(".jfif", StringComparison.OrdinalIgnoreCase))
        .ToList();

    int added = 0;

    foreach (var file in files)
    {
        var fileName = Path.GetFileName(file);
        var imagePath = $"/assets/img/meme-cats/{fileName}";

        var exists = await db.MemeCats.AnyAsync(c => c.ImagePath == imagePath);
        if (exists) continue;

        var name = Path.GetFileNameWithoutExtension(fileName)
            .Replace("-", " ")
            .Replace("_", " ");

        name = System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(name);

        db.MemeCats.Add(new MemeCat
        {
            Name = name,
            ImagePath = imagePath,
            Description = $"Мемний котик: {name}.",
            EmbeddingJson = ""
        });

        added++;
    }

    await db.SaveChangesAsync();

    return Results.Ok(new
    {
        found = files.Count,
        added
    });
});
static async Task<AppUser?> GetCurrentUserAsync(AppDb db, ClaimsPrincipal user)
{
    if (user.Identity?.IsAuthenticated != true)
        return null;

    var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!int.TryParse(userIdStr, out var userId))
        return null;

    return await db.Users.FirstOrDefaultAsync(u => u.Id == userId);
}

static bool IsEmployeeOrAdmin(AppUser user)
{
    return user.Role == UserRole.Employee || user.Role == UserRole.Admin;
}

app.MapGet("/api/employee/orders", async (AppDb db, ClaimsPrincipal principal) =>
{
    var currentUser = await GetCurrentUserAsync(db, principal);

    if (currentUser is null)
        return Results.Unauthorized();

    if (!IsEmployeeOrAdmin(currentUser))
        return Results.Forbid();

    var orders = await db.Orders
        .Include(o => o.User)
        .Include(o => o.Items)
        .OrderByDescending(o => o.CreatedAtUtc)
        .Select(o => new
        {
            id = o.Id,
            userLogin = o.User.Login,
            status = o.Status.ToString(),
            createdAtUtc = o.CreatedAtUtc,
            totalPriceText = o.TotalPriceText,
            items = o.Items.Select(i => new
            {
                name = i.NameSnapshot,
                quantity = i.Quantity,
                unitPriceText = i.UnitPriceTextSnapshot
            })
        })
        .ToListAsync();

    return Results.Ok(orders);
});

app.MapPut("/api/employee/orders/{orderId:int}/status", async (
    int orderId,
    CatsCoffee.Dtos.UpdateOrderStatusRequest req,
    AppDb db,
    ClaimsPrincipal principal) =>
{
    var currentUser = await GetCurrentUserAsync(db, principal);

    if (currentUser is null)
        return Results.Unauthorized();

    if (!IsEmployeeOrAdmin(currentUser))
        return Results.Forbid();

    if (string.IsNullOrWhiteSpace(req.Status))
        return Results.BadRequest("Status is required.");

    if (!Enum.TryParse<OrderStatus>(req.Status, ignoreCase: true, out var newStatus))
        return Results.BadRequest("Invalid status.");

    var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == orderId);

    if (order is null)
        return Results.NotFound();

    order.Status = newStatus;

    await db.SaveChangesAsync();

    return Results.Ok(new
    {
        id = order.Id,
        status = order.Status.ToString()
    });
});
app.MapDelete("/api/employee/orders/clear-finished", async (
    AppDb db,
    ClaimsPrincipal principal) =>
{
    var currentUser = await GetCurrentUserAsync(db, principal);

    if (currentUser is null)
        return Results.Unauthorized();

    if (!IsEmployeeOrAdmin(currentUser))
        return Results.Forbid();

    var orders = await db.Orders
        .Include(o => o.Items)
        .Where(o =>
            o.Status == OrderStatus.Completed ||
            o.Status == OrderStatus.Cancelled)
        .ToListAsync();

    if (orders.Count == 0)
        return Results.Ok(new { deleted = 0 });

    db.Orders.RemoveRange(orders);
    await db.SaveChangesAsync();

    return Results.Ok(new { deleted = orders.Count });
});

app.MapGet("/api/employee/bookings", async (AppDb db, ClaimsPrincipal principal) =>
{
    var currentUser = await GetCurrentUserAsync(db, principal);

    if (currentUser is null)
        return Results.Unauthorized();

    if (!IsEmployeeOrAdmin(currentUser))
        return Results.Forbid();

    var bookings = await db.Bookings
        .Include(b => b.User)
        .Include(b => b.CafeLocation)
        .OrderByDescending(b => b.StartAtUtc)
        .Select(b => new
        {
            id = b.Id,
            userLogin = b.User.Login,
            locationName = b.CafeLocation.Name,
            startAtUtc = b.StartAtUtc,
            durationMinutes = b.DurationMinutes,
            guestsCount = b.GuestsCount,
            status = b.Status.ToString(),
            notes = b.Notes,
            createdAtUtc = b.CreatedAtUtc
        })
        .ToListAsync();

    return Results.Ok(bookings);
});

app.MapPut("/api/employee/bookings/{bookingId:int}/status", async (
    int bookingId,
    CatsCoffee.Dtos.UpdateBookingStatusRequest req,
    AppDb db,
    ClaimsPrincipal principal) =>
{
    var currentUser = await GetCurrentUserAsync(db, principal);

    if (currentUser is null)
        return Results.Unauthorized();

    if (!IsEmployeeOrAdmin(currentUser))
        return Results.Forbid();

    if (string.IsNullOrWhiteSpace(req.Status))
        return Results.BadRequest("Status is required.");

    if (!Enum.TryParse<BookingStatus>(req.Status, true, out var newStatus))
        return Results.BadRequest("Invalid status.");

    var booking = await db.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId);

    if (booking is null)
        return Results.NotFound();

    booking.Status = newStatus;

    await db.SaveChangesAsync();

    return Results.Ok(new
    {
        id = booking.Id,
        status = booking.Status.ToString()
    });
});

app.MapDelete("/api/employee/bookings/clear-finished", async (
    AppDb db,
    ClaimsPrincipal principal) =>
{
    var currentUser = await GetCurrentUserAsync(db, principal);

    if (currentUser is null)
        return Results.Unauthorized();

    if (!IsEmployeeOrAdmin(currentUser))
        return Results.Forbid();

    var bookings = await db.Bookings
        .Where(b =>
            b.Status == BookingStatus.Completed ||
            b.Status == BookingStatus.Cancelled)
        .ToListAsync();

    if (bookings.Count == 0)
        return Results.Ok(new { deleted = 0 });

    db.Bookings.RemoveRange(bookings);
    await db.SaveChangesAsync();

    return Results.Ok(new { deleted = bookings.Count });
});

app.Run();

