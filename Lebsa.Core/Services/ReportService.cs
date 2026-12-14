using Lebsa.Core.Data;
using Lebsa.Core.Models;

namespace Lebsa.Core.Services;

public record BestSeller(string ProductName, int Quantity, int RevenueDt);

public record LowStockLine(string ProductName, string Size, int Stock);

/// <summary>The numbers shown by the "Sales report" menu option.</summary>
public class SalesReport
{
    public int OrdersTotal { get; init; }
    public int RevenueDt { get; init; }                                   // cancelled orders not counted
    public required Dictionary<OrderStatus, int> OrdersByStatus { get; init; }
    public required List<BestSeller> BestSellers { get; init; }
    public required List<LowStockLine> LowStock { get; init; }
}

/// <summary>Builds the sales report from the orders and products in the database.</summary>
public class ReportService
{
    private readonly OrderRepository _orders;
    private readonly ProductRepository _products;

    public ReportService(OrderRepository orders, ProductRepository products)
    {
        _orders = orders;
        _products = products;
    }

    public SalesReport Build()
    {
        var orders = _orders.GetAll();
        var kept = orders.Where(order => !order.IsCancelled).ToList();   // cancelled orders are not sales

        var bestSellers = kept
            .SelectMany(order => order.Items)
            .GroupBy(item => item.ProductName)
            .Select(group => new BestSeller(group.Key, group.Sum(item => item.Quantity), group.Sum(item => item.LineTotal)))
            .OrderByDescending(seller => seller.Quantity)
            .ThenBy(seller => seller.ProductName)
            .Take(5)
            .ToList();

        var lowStock = _products.GetAll()
            .Where(product => product.IsActive)
            .SelectMany(product => product.Sizes
                .Where(size => size.IsSoldOut || size.IsLow)
                .Select(size => new LowStockLine(product.Name, size.Size, size.Stock)))
            .OrderBy(line => line.Stock)
            .ThenBy(line => line.ProductName)
            .ToList();

        var byStatus = Enum.GetValues<OrderStatus>()
            .ToDictionary(status => status, status => orders.Count(order => order.Status == status));

        return new SalesReport
        {
            OrdersTotal = orders.Count,
            RevenueDt = kept.Sum(order => order.TotalDt),
            OrdersByStatus = byStatus,
            BestSellers = bestSellers,
            LowStock = lowStock
        };
    }
}
