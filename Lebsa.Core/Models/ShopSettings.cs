namespace Lebsa.Core.Models;

/// <summary>Shop-wide values kept in the "settings" table.</summary>
public class ShopSettings
{
    public string Currency { get; init; } = "DT";
    public int DeliveryFeeDt { get; init; }
    public int FreeDeliveryFromDt { get; init; }

    /// <summary>Delivery costs the flat fee, unless the order reaches the free-delivery limit.</summary>
    public int DeliveryFor(int subtotalDt) => subtotalDt >= FreeDeliveryFromDt ? 0 : DeliveryFeeDt;
}
