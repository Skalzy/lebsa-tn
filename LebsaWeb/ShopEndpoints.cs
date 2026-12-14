using System.Globalization;
using Lebsa.Core.Data;
using Lebsa.Core.Models;
using Lebsa.Core.Services;

namespace LebsaWeb;

/// <summary>The JSON API used by the shop, checkout and admin pages.</summary>
public static class ShopEndpoints
{
    public static void MapShopEndpoints(this WebApplication app)
    {
        // ---------------------------------------------------------- public
        app.MapGet("/api/products", (CatalogService catalog) =>
        {
            var data = catalog.GetShopCatalog();
            return new CatalogDto(
                new ShopInfo(data.Settings.Currency, data.Settings.DeliveryFeeDt, data.Settings.FreeDeliveryFromDt),
                data.Categories,
                data.Products.Select(product => new ProductDto(
                    product.Id,
                    product.Name,
                    product.Subtitle,
                    product.PriceDt,
                    product.Category.Name,
                    product.ImageUrl,
                    product.Tag,
                    product.Sizes.Select(size => size.Size).ToList(),
                    product.Sizes.ToDictionary(size => size.Size, size => size.Stock))).ToList());
        });

        app.MapPost("/api/orders", (OrderRequest request, OrderService orders) =>
            Results.Json(orders.PlaceOrder(request), statusCode: StatusCodes.Status201Created));

        // ---------------------------------------------------------- admin (password needed)
        var admin = app.MapGroup("/api/admin").AddEndpointFilter<AdminAuthFilter>();

        admin.MapGet("/orders", (OrderRepository orders) =>
        {
            var all = orders.GetAll();
            var stats = new AdminStatsDto(
                all.Count,
                all.Count(order => order.Status == OrderStatus.New),
                all.Where(order => !order.IsCancelled).Sum(order => order.TotalDt));

            return new AdminOrdersDto(all.Take(500).Select(ToDto).ToList(), stats);
        });

        admin.MapPatch("/orders/{id:int}", (int id, StatusUpdate body, OrderService orders) =>
        {
            var change = orders.ChangeStatus(id, body.Status);
            return new StatusChangeDto(true, change switch
            {
                StockChange.Returned => "returned",
                StockChange.TakenAgain => "taken",
                _ => null
            });
        });

        admin.MapGet("/products", (ProductRepository products) =>
            new AdminProductsDto(products.GetAll().Select(product => new AdminProductDto(
                product.Id,
                product.Name,
                product.Category.Name,
                product.PriceDt,
                product.IsActive,
                product.Sizes.Select(size => new AdminSizeDto(size.Size, size.Stock)).ToList())).ToList()));

        admin.MapPatch("/products/{id}", (string id, ProductUpdate body, CatalogService catalog) =>
        {
            catalog.UpdateProduct(id, body);
            return new OkDto(true);
        });
    }

    private static AdminOrderDto ToDto(Order order) => new(
        order.Id,
        order.OrderNumber,
        order.Delivery.FullName,
        order.Delivery.Phone,
        order.Delivery.Address,
        order.Delivery.Governorate,
        order.Delivery.City,
        order.Delivery.PostalCode,
        order.SubtotalDt,
        order.DeliveryFeeDt,
        order.TotalDt,
        order.Status.ToDb(),
        order.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),   // UTC, the admin page converts it
        order.Items.Select(item => new AdminOrderItemDto(item.ProductName, item.Size, item.Quantity, item.UnitPriceDt)).ToList());
}
