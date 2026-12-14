using Lebsa.Core.Data;
using Lebsa.Core.Models;

namespace Lebsa.Core.Services;

/// <summary>The business rules for orders: checking the input, pricing, and changing the status.</summary>
public class OrderService
{
    private const int MaxLines = 50;
    private const int MaxPerItem = 20;

    private readonly OrderRepository _orders;
    private readonly ProductRepository _products;
    private readonly SettingsRepository _settings;

    public OrderService(OrderRepository orders, ProductRepository products, SettingsRepository settings)
    {
        _orders = orders;
        _products = products;
        _settings = settings;
    }

    /// <summary>
    /// Checks an order from the checkout page, prices it from the database (never from the browser),
    /// saves it and takes the pieces out of stock.
    /// </summary>
    public PlacedOrder PlaceOrder(OrderRequest request)
    {
        // ---- delivery details (checked here too: the browser's checks can be skipped)
        var fullName = CleanText(request.FullName, 3, 80);
        if (fullName is null || fullName.Split(' ').Length < 2)
            throw new InvalidInputException("Please enter your first and last name.");

        var phone = NormalizePhone(request.Phone)
            ?? throw new InvalidInputException("Enter a Tunisian phone number with 8 digits.");

        var address = CleanText(request.Address, 5, 200)
            ?? throw new InvalidInputException("Please enter your street address.");

        if (request.Governorate is null || !Governorates.All.Contains(request.Governorate))
            throw new InvalidInputException("Please choose your governorate.");

        var city = CleanText(request.City, 2, 80)
            ?? throw new InvalidInputException("Please enter your city or delegation.");

        if (request.PostalCode is null || !IsDigits(request.PostalCode, 4))
            throw new InvalidInputException("The postal code has 4 digits.");

        // ---- cart lines (the same product and size twice becomes one line)
        if (request.Items is null || request.Items.Count < 1 || request.Items.Count > MaxLines)
            throw new InvalidInputException("Your cart is empty.");

        var wanted = new Dictionary<(string Id, string Size), int>();
        foreach (var line in request.Items)
        {
            if (line is null || string.IsNullOrEmpty(line.Id) || line.Size is null || line.Qty < 1 || line.Qty > MaxPerItem)
                throw new InvalidInputException("Your cart has an invalid item.");

            var key = (line.Id, line.Size);
            wanted[key] = wanted.GetValueOrDefault(key) + line.Qty;
            if (wanted[key] > MaxPerItem)
                throw new InvalidInputException($"You can order at most {MaxPerItem} of the same item.");
        }

        // ---- prices come from the database
        var products = _products.GetAll().ToDictionary(product => product.Id);
        var items = new List<OrderItem>();

        foreach (var ((productId, size), quantity) in wanted)
        {
            if (!products.TryGetValue(productId, out var product) || !product.IsActive ||
                product.Sizes.All(s => s.Size != size))
            {
                throw new InvalidInputException(
                    "One of the items in your cart is no longer available. Please reload the shop.");
            }

            items.Add(new OrderItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                Size = size,
                Quantity = quantity,
                UnitPriceDt = product.PriceDt
            });
        }

        var subtotal = items.Sum(item => item.LineTotal);
        var deliveryFee = _settings.Load().DeliveryFor(subtotal);

        var order = new Order
        {
            Delivery = new DeliveryInfo
            {
                FullName = fullName,
                Phone = phone,
                Address = address,
                City = city,
                Governorate = request.Governorate,
                PostalCode = request.PostalCode
            },
            SubtotalDt = subtotal,
            DeliveryFeeDt = deliveryFee,
            TotalDt = subtotal + deliveryFee,
            Status = OrderStatus.New
        };
        order.Items.AddRange(items);

        var id = _orders.Create(order);   // refuses the order if the stock is not enough
        return new PlacedOrder(Order.FormatNumber(id), order.ItemCount, subtotal, deliveryFee, order.TotalDt);
    }

    /// <summary>Changes an order's status from the admin page ("shipped", "cancelled"...).</summary>
    public StockChange ChangeStatus(int orderId, string? statusText)
    {
        var known = Enum.GetNames<OrderStatus>().Any(name => string.Equals(name, statusText, StringComparison.OrdinalIgnoreCase));
        if (!known) throw new InvalidInputException("Unknown status.");

        return _orders.ChangeStatus(orderId, Enum.Parse<OrderStatus>(statusText!, ignoreCase: true));
    }

    // ------------------------------------------------------------ small helpers

    /// <summary>Trims and collapses spaces; null if missing or the wrong length.</summary>
    private static string? CleanText(string? value, int minimum, int maximum)
    {
        if (value is null) return null;
        var text = string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return text.Length >= minimum && text.Length <= maximum ? text : null;
    }

    /// <summary>Accepts "20 123 456", "+216 20 123 456", "0021620123456"... and returns "+216 20 123 456".</summary>
    private static string? NormalizePhone(string? value)
    {
        if (value is null) return null;
        var digits = new string(value.Where(c => c is >= '0' and <= '9').ToArray());
        if (digits.Length > 8 && digits.StartsWith("00216")) digits = digits[5..];
        else if (digits.Length > 8 && digits.StartsWith("216")) digits = digits[3..];
        if (digits.Length != 8) return null;
        return $"+216 {digits[..2]} {digits[2..5]} {digits[5..]}";
    }

    private static bool IsDigits(string value, int length) =>
        value.Length == length && value.All(c => c is >= '0' and <= '9');
}
