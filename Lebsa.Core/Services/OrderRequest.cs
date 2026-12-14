namespace Lebsa.Core.Services;

/// <summary>One line of the cart as the browser sends it: product code, size and quantity.</summary>
public record OrderLineRequest(string? Id, string? Size, int Qty);

/// <summary>An order as the checkout page sends it. Every field is checked again by <see cref="OrderService"/>.</summary>
public record OrderRequest(
    string? FullName,
    string? Phone,
    string? Address,
    string? Governorate,
    string? City,
    string? PostalCode,
    List<OrderLineRequest>? Items);

/// <summary>What the customer is told after a successful order.</summary>
public record PlacedOrder(string OrderNumber, int ItemCount, int Subtotal, int Delivery, int Total);
