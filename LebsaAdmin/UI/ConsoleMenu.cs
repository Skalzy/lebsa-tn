using Lebsa.Core;
using Lebsa.Core.Data;
using Lebsa.Core.Models;
using Lebsa.Core.Services;
using Microsoft.Data.Sqlite;

namespace LebsaAdmin.UI;

/// <summary>The text menu of the back-office tool.</summary>
public class ConsoleMenu
{
    private readonly ProductRepository _products;
    private readonly OrderRepository _orders;
    private readonly ReportService _reports;

    public ConsoleMenu(ProductRepository products, OrderRepository orders, ReportService reports)
    {
        _products = products;
        _orders = orders;
        _reports = reports;
    }

    public void Run()
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("=== lebsa.tn - back office ===");
            Console.WriteLine(" 1. Products and stock");
            Console.WriteLine(" 2. List orders");
            Console.WriteLine(" 3. Show one order");
            Console.WriteLine(" 4. Change an order's status");
            Console.WriteLine(" 5. Update stock");
            Console.WriteLine(" 6. Sales report");
            Console.WriteLine(" 0. Quit");

            var choice = Ask("Your choice");
            if (choice is null) return;   // no more input

            try
            {
                switch (choice)
                {
                    case "1": ShowProducts(); break;
                    case "2": ShowOrders(); break;
                    case "3": ShowOrder(); break;
                    case "4": ChangeOrderStatus(); break;
                    case "5": UpdateStock(); break;
                    case "6": ShowReport(); break;
                    case "0": return;
                    default: Console.WriteLine("Please type a number from the menu."); break;
                }
            }
            catch (Exception error) when (error is ShopException or SqliteException)
            {
                Console.WriteLine($"Error: {error.Message}");
            }
        }
    }

    // ---------------------------------------------------------------- 1. products

    private void ShowProducts()
    {
        var products = _products.GetAll();
        Console.WriteLine();
        Console.WriteLine("{0,-4}{1,-22}{2,-13}{3,8}   {4}", "#", "Product", "Category", "Price", "Stock by size");
        for (var i = 0; i < products.Count; i++)
        {
            var product = products[i];
            var stock = string.Join("  ", product.Sizes.Select(DescribeSize));
            Console.WriteLine("{0,-4}{1,-22}{2,-13}{3,5} DT   {4}{5}",
                i + 1, product.Name, product.Category.Name, product.PriceDt, stock, product.IsActive ? "" : "   [hidden]");
        }
    }

    private static string DescribeSize(ProductSize size) =>
        $"{size.Size}:{size.Stock}" + (size.IsSoldOut ? "(out)" : size.IsLow ? "(low)" : "");

    // ---------------------------------------------------------------- 2. orders

    private void ShowOrders()
    {
        OrderStatus? filter = null;
        var text = Ask("Only one status? (new / confirmed / shipped / delivered / cancelled) - Enter for all");
        if (!string.IsNullOrEmpty(text))
        {
            if (!Enum.TryParse<OrderStatus>(text, ignoreCase: true, out var parsed))
            {
                Console.WriteLine("That is not a status.");
                return;
            }
            filter = parsed;
        }

        var orders = _orders.GetAll(filter);
        if (orders.Count == 0)
        {
            Console.WriteLine("No orders.");
            return;
        }

        Console.WriteLine();
        Console.WriteLine("{0,-10}{1,-18}{2,-24}{3,6}{4,9}  {5}", "Order", "Date", "Customer", "Items", "Total", "Status");
        foreach (var order in orders)
        {
            Console.WriteLine("{0,-10}{1,-18:yyyy-MM-dd HH:mm}{2,-24}{3,6}{4,6} DT  {5}",
                order.OrderNumber, order.CreatedAt.ToLocalTime(), Shorten(order.Delivery.FullName, 22), order.ItemCount, order.TotalDt, order.Status);
        }
    }

    // ---------------------------------------------------------------- 3. one order

    private void ShowOrder()
    {
        var order = AskOrder();
        if (order is null) return;

        Console.WriteLine();
        Console.WriteLine($"{order.OrderNumber}   {order.CreatedAt.ToLocalTime():yyyy-MM-dd HH:mm}   status: {order.Status}");
        Console.WriteLine($"Customer: {order.Delivery.FullName}, {order.Delivery.Phone}");
        Console.WriteLine($"Deliver to: {order.Delivery.FullAddress}");
        Console.WriteLine("Items:");
        foreach (var item in order.Items)
        {
            Console.WriteLine("  {0}x {1} ({2})  {3} DT each = {4} DT", item.Quantity, item.ProductName, item.Size, item.UnitPriceDt, item.LineTotal);
        }
        Console.WriteLine($"Subtotal {order.SubtotalDt} DT + delivery {order.DeliveryFeeDt} DT = {order.TotalDt} DT (cash on delivery)");
    }

    // ---------------------------------------------------------------- 4. change status

    private void ChangeOrderStatus()
    {
        var order = AskOrder();
        if (order is null) return;

        var statuses = Enum.GetValues<OrderStatus>();
        Console.WriteLine($"{order.OrderNumber} is currently: {order.Status}");
        for (var i = 0; i < statuses.Length; i++) Console.WriteLine($" {i + 1}. {statuses[i]}");

        var number = AskNumber("New status (number)", 1, statuses.Length);
        if (number is null) return;

        var newStatus = statuses[number.Value - 1];
        var stockChange = _orders.ChangeStatus(order.Id, newStatus);
        Console.WriteLine($"{order.OrderNumber} is now: {newStatus}.");
        if (stockChange == StockChange.Returned) Console.WriteLine("The pieces were put back in stock.");
        if (stockChange == StockChange.TakenAgain) Console.WriteLine("The pieces were taken out of stock again.");
    }

    // ---------------------------------------------------------------- 5. stock

    private void UpdateStock()
    {
        var products = _products.GetAll();
        ShowProducts();

        var productNumber = AskNumber("Product (number)", 1, products.Count);
        if (productNumber is null) return;
        var product = products[productNumber.Value - 1];

        Console.WriteLine($"{product.Name}: {string.Join("  ", product.Sizes.Select(DescribeSize))}");
        var sizeText = Ask("Size");
        var size = product.Sizes.FirstOrDefault(s => string.Equals(s.Size, sizeText, StringComparison.OrdinalIgnoreCase));
        if (size is null)
        {
            Console.WriteLine("That size does not exist for this product.");
            return;
        }

        var newStock = AskNumber($"New stock for {product.Name} ({size.Size}), now {size.Stock}", 0, 100000);
        if (newStock is null) return;

        _products.SetStock(product.Id, size.Size, size.Stock, newStock.Value);
        Console.WriteLine($"Saved: {product.Name} ({size.Size}) {size.Stock} -> {newStock.Value}");
    }

    // ---------------------------------------------------------------- 6. report

    private void ShowReport()
    {
        var report = _reports.Build();
        Console.WriteLine();
        Console.WriteLine($"Orders: {report.OrdersTotal}      Revenue (cancelled not counted): {report.RevenueDt} DT");
        Console.WriteLine("By status: " + string.Join(", ", report.OrdersByStatus.Select(pair => $"{pair.Key} {pair.Value}")));

        Console.WriteLine();
        Console.WriteLine("Best sellers:");
        if (report.BestSellers.Count == 0) Console.WriteLine("  (nothing sold yet)");
        foreach (var seller in report.BestSellers)
            Console.WriteLine("  {0,-24}{1,4} sold   {2,6} DT", seller.ProductName, seller.Quantity, seller.RevenueDt);

        Console.WriteLine();
        Console.WriteLine($"Low or sold-out sizes ({ProductSize.LowStockLimit} or fewer):");
        if (report.LowStock.Count == 0) Console.WriteLine("  (none)");
        foreach (var line in report.LowStock)
            Console.WriteLine("  {0,-24}{1,-10}{2} left", line.ProductName, line.Size, line.Stock);
    }

    // ---------------------------------------------------------------- input helpers

    private static string? Ask(string question)
    {
        Console.Write($"{question}: ");
        return Console.ReadLine()?.Trim();
    }

    /// <summary>Asks for a whole number in a range. Returns null if the answer is empty or invalid.</summary>
    private static int? AskNumber(string question, int min, int max)
    {
        var text = Ask(question);
        if (string.IsNullOrEmpty(text)) return null;
        if (int.TryParse(text, out var number) && number >= min && number <= max) return number;
        Console.WriteLine($"Please type a whole number from {min} to {max}.");
        return null;
    }

    /// <summary>Asks for an order number: "7" and "LB-00007" both work.</summary>
    private Order? AskOrder()
    {
        var text = Ask("Order number (e.g. 7 or LB-00007)");
        if (string.IsNullOrEmpty(text)) return null;

        if (text.StartsWith("LB-", StringComparison.OrdinalIgnoreCase)) text = text[3..];
        if (!int.TryParse(text, out var id))
        {
            Console.WriteLine("That is not an order number.");
            return null;
        }

        var order = _orders.GetById(id);
        if (order is null) Console.WriteLine("There is no such order.");
        return order;
    }

    private static string Shorten(string text, int length) =>
        text.Length <= length ? text : text[..(length - 1)] + ".";
}
