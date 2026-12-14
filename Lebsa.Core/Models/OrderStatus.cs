namespace Lebsa.Core.Models;

/// <summary>The steps an order goes through. Stored in the database as lowercase text.</summary>
public enum OrderStatus
{
    New,
    Confirmed,
    Shipped,
    Delivered,
    Cancelled
}

public static class OrderStatusExtensions
{
    /// <summary>Text saved in the "status" column, e.g. "confirmed".</summary>
    public static string ToDb(this OrderStatus status) => status.ToString().ToLowerInvariant();

    public static OrderStatus FromDb(string value) => Enum.Parse<OrderStatus>(value, ignoreCase: true);
}
