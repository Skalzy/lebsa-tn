using System.Text.Json.Serialization;

namespace LebsaWeb;

// The shapes of the JSON the website's JavaScript sends and receives.
// Public pages use camelCase (automatic); the admin page uses snake_case names, set one by one.

public record ErrorDto(string Error);

public record OkDto(bool Ok);

// ---------------------------------------------------------------- shop page

public record ShopInfo(string Currency, int DeliveryFee, int FreeDeliveryFrom);

public record ProductDto(
    string Id,
    string Name,
    string Sub,
    int Price,
    string Category,
    string Img,
    string? Tag,
    List<string> Sizes,
    Dictionary<string, int> Stock);

public record CatalogDto(ShopInfo Shop, List<string> Categories, List<ProductDto> Products);

// ---------------------------------------------------------------- admin page

public record StatusUpdate(string? Status);

public record StatusChangeDto(bool Ok, string? Stock);

public record AdminOrderItemDto(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("size")] string Size,
    [property: JsonPropertyName("quantity")] int Quantity,
    [property: JsonPropertyName("unit_price_dt")] int UnitPriceDt);

public record AdminOrderDto(
    [property: JsonPropertyName("id")] int Id,
    [property: JsonPropertyName("order_number")] string OrderNumber,
    [property: JsonPropertyName("full_name")] string FullName,
    [property: JsonPropertyName("phone")] string Phone,
    [property: JsonPropertyName("address")] string Address,
    [property: JsonPropertyName("governorate")] string Governorate,
    [property: JsonPropertyName("city")] string City,
    [property: JsonPropertyName("postal_code")] string PostalCode,
    [property: JsonPropertyName("subtotal_dt")] int SubtotalDt,
    [property: JsonPropertyName("delivery_fee_dt")] int DeliveryFeeDt,
    [property: JsonPropertyName("total_dt")] int TotalDt,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("created_at")] string CreatedAt,
    [property: JsonPropertyName("items")] List<AdminOrderItemDto> Items);

public record AdminStatsDto(
    [property: JsonPropertyName("orders_total")] int OrdersTotal,
    [property: JsonPropertyName("orders_new")] int OrdersNew,
    [property: JsonPropertyName("revenue_dt")] int RevenueDt);

public record AdminOrdersDto(List<AdminOrderDto> Orders, AdminStatsDto Stats);

public record AdminSizeDto(string Size, int Stock);

public record AdminProductDto(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("category")] string Category,
    [property: JsonPropertyName("price_dt")] int PriceDt,
    [property: JsonPropertyName("is_active")] bool IsActive,
    [property: JsonPropertyName("sizes")] List<AdminSizeDto> Sizes);

public record AdminProductsDto(List<AdminProductDto> Products);
