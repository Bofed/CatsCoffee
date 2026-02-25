using Microsoft.EntityFrameworkCore;

namespace CatsCoffee.Models;

public class AppDb : DbContext
{
    public AppDb(DbContextOptions<AppDb> options) : base(options) { }

    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Cat> Cats => Set<Cat>();
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();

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
    }
}