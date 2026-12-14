namespace Lebsa.Core.Models;

/// <summary>An item for sale in the shop.</summary>
public class Product
{
    public required string Id { get; init; }          // short code, e.g. "hoodie-black"
    public required string Name { get; init; }
    public string Subtitle { get; init; } = "";
    public required Category Category { get; init; }
    public int PriceDt { get; set; }                  // price in Tunisian dinars
    public required string ImageUrl { get; init; }    // a file next to the site, or a web address
    public string? Tag { get; init; }                 // "New", "Best seller" or nothing
    public bool IsActive { get; set; }                // false = hidden from the shop

    public List<ProductSize> Sizes { get; } = new();

    /// <summary>Pieces left, all sizes together.</summary>
    public int TotalStock => Sizes.Sum(size => size.Stock);

    public bool IsSoldOut => TotalStock == 0;
}
