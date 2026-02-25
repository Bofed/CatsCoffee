using System;
using System.Collections.Generic;

namespace CatsCoffee.Models;

public class Cart
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public List<CartItem> Items { get; set; } = [];
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}