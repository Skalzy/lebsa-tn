namespace Lebsa.Core.Models;

/// <summary>One line of an order: a product in a size, bought in some quantity.</summary>
public class OrderItem
{
    public required string ProductId { get; init; }
    public required string ProductName { get; init; }   // copied when the order was placed
    public required string Size { get; init; }
    public int Quantity { get; init; }
    public int UnitPriceDt { get; init; }                // price at the time of purchase

    public int LineTotal => Quantity * UnitPriceDt;
}
