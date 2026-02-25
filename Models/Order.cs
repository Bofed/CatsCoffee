using System;
using System.Collections.Generic;

namespace CatsCoffee.Models;

public class Order
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public OrderStatus Status { get; set; } = OrderStatus.Created;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public string TotalPriceText { get; set; } = "";

    public List<OrderItem> Items { get; set; } = [];
}