using Lebsa.Core.Data;
using Lebsa.Core.Models;

namespace Lebsa.Core.Services;

/// <summary>What the shop page shows: the settings and the products that are visible.</summary>
public record Catalog(ShopSettings Settings, List<string> Categories, List<Product> Products);

/// <summary>Reads the catalogue for the shop page and saves the admin's changes to products.</summary>
public class CatalogService
{
    private const int MaxPriceDt = 100_000;

    private readonly ProductRepository _products;
    private readonly SettingsRepository _settings;

    public CatalogService(ProductRepository products, SettingsRepository settings)
    {
        _products = products;
        _settings = settings;
    }

    /// <summary>Visible products only; a category with no visible product is not listed.</summary>
    public Catalog GetShopCatalog()
    {
        var visible = _products.GetAll().Where(product => product.IsActive).ToList();
        var categories = visible.Select(product => product.Category.Name).Distinct().ToList();
        return new Catalog(_settings.Load(), categories, visible);
    }

    /// <summary>Checks the admin's changes and saves them.</summary>
    public void UpdateProduct(string productId, ProductUpdate update)
    {
        if (update.Price is null && update.Active is null && update.Stock is null)
            throw new InvalidInputException("Nothing to update.");

        if (update.Price is < 0 or > MaxPriceDt)
            throw new InvalidInputException("The price must be a whole number of DT.");

        if (update.Stock is not null && update.Stock.Values.Any(edit => edit.To < 0 || edit.To > MaxPriceDt))
            throw new InvalidInputException("Stock must be a whole number, 0 or more.");

        _products.Update(productId, update);
    }
}
