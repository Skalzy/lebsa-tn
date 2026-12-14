namespace Lebsa.Core.Models;

/// <summary>A customer order (cash on delivery).</summary>
public class Order
{
    public int Id { get; init; }
    public required DeliveryInfo Delivery { get; init; }
    public int SubtotalDt { get; init; }
    public int DeliveryFeeDt { get; init; }
    public int TotalDt { get; init; }
    public OrderStatus Status { get; set; }
    public DateTime CreatedAt { get; init; }              // UTC, as stored in the database

    public List<OrderItem> Items { get; } = new();

    /// <summary>The number the customer sees, e.g. "LB-00007".</summary>
    public string OrderNumber => FormatNumber(Id);

    public static string FormatNumber(int id) => $"LB-{id:D5}";

    /// <summary>Pieces in the order, all lines together.</summary>
    public int ItemCount => Items.Sum(item => item.Quantity);

    public bool IsCancelled => Status == OrderStatus.Cancelled;
}
