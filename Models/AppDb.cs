using Microsoft.EntityFrameworkCore;

namespace CatsCoffee.Models;

public class AppDb : DbContext
{
    public AppDb(DbContextOptions<AppDb> options) : base(options) { }

    public DbSet<MemeCat> MemeCats => Set<MemeCat>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Cat> Cats => Set<Cat>();
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<CatCharacteristics> CatCharacteristics => Set<CatCharacteristics>();
    public DbSet<UserPreferences> UserPreferences => Set<UserPreferences>();
    public DbSet<CafeLocation> CafeLocations => Set<CafeLocation>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<CatReview> CatReviews => Set<CatReview>();
    public DbSet<CatPost> CatPosts => Set<CatPost>();
    public DbSet<CatPostComment> CatPostComments => Set<CatPostComment>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MenuItem>()
            .HasIndex(x => x.Key)
            .IsUnique();

        modelBuilder.Entity<AppUser>()
            .HasIndex(x => x.Login)
            .IsUnique();

        modelBuilder.Entity<Cat>()
            .HasIndex(x => x.Key)
            .IsUnique();

        modelBuilder.Entity<Cart>()
            .HasIndex(x => x.UserId)
            .IsUnique();

        modelBuilder.Entity<CartItem>()
            .HasIndex(x => new { x.CartId, x.MenuItemId })
            .IsUnique();

        modelBuilder.Entity<UserProfile>()
            .HasKey(p => p.UserId);

        modelBuilder.Entity<UserProfile>()
            .HasOne(p => p.User)
            .WithOne(u => u.Profile)
            .HasForeignKey<UserProfile>(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // -------------------------
        // NEW: CatCharacteristics (1:1 Cat)
        modelBuilder.Entity<CatCharacteristics>()
            .HasKey(x => x.CatId);

        modelBuilder.Entity<CatCharacteristics>()
            .HasOne(x => x.Cat)
            .WithOne(c => c.Characteristics)
            .HasForeignKey<CatCharacteristics>(x => x.CatId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<UserPreferences>()
            .HasKey(x => x.UserId);

        modelBuilder.Entity<UserPreferences>()
            .HasOne(x => x.User)
            .WithOne(u => u.Preferences)
            .HasForeignKey<UserPreferences>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CafeLocation>()
            .HasIndex(x => x.Key)
            .IsUnique();

        modelBuilder.Entity<Booking>()
            .HasOne(b => b.User)
            .WithMany(u => u.Bookings)
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Booking>()
            .HasOne(b => b.CafeLocation)
            .WithMany() 
            .HasForeignKey(b => b.CafeLocationId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Booking>()
            .HasIndex(b => new { b.CafeLocationId, b.StartAtUtc });

        modelBuilder.Entity<CatReview>()
            .HasOne(r => r.User)
            .WithMany(u => u.CatReviews)
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CatReview>()
            .HasOne(r => r.Cat)
            .WithMany(c => c.Reviews)
            .HasForeignKey(r => r.CatId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CatReview>()
            .HasIndex(r => new { r.UserId, r.CatId })
            .IsUnique();

        modelBuilder.Entity<CatPostComment>()
            .HasOne(c => c.User)
            .WithMany(u => u.CatPostComments)
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<CatPostComment>()
            .HasOne(c => c.Post)
            .WithMany(p => p.Comments)
            .HasForeignKey(c => c.PostId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<AppUser>()
            .HasIndex(x => x.Email)
            .IsUnique()
            .HasFilter("[Email] IS NOT NULL");

        modelBuilder.Entity<PasswordResetToken>()
            .HasOne(x => x.User)
            .WithMany(u => u.PasswordResetTokens)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<PasswordResetToken>()
            .HasIndex(x => x.TokenHash)
            .IsUnique();

        modelBuilder.Entity<PasswordResetToken>()
            .HasIndex(x => new { x.UserId, x.IsUsed, x.ExpiresAtUtc });
    }
}