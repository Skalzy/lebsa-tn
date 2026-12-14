namespace Lebsa.Core.Models;

/// <summary>One size of a product (S, M, 42, "One size"...) and how many pieces are left.</summary>
public class ProductSize
{
    /// <summary>A size with this many pieces or fewer is flagged as "low".</summary>
    public const int LowStockLimit = 3;

    public required string Size { get; init; }
    public int Stock { get; set; }

    public bool IsSoldOut => Stock == 0;
    public bool IsLow => Stock > 0 && Stock <= LowStockLimit;
}
