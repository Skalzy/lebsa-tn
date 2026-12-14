namespace Lebsa.Core.Models;

/// <summary>A group of products: Hoodies, Tops, Jackets, Pants, Shoes, Accessories.</summary>
public class Category
{
    public int Id { get; init; }
    public required string Name { get; init; }
}
