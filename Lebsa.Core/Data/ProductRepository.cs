using Lebsa.Core.Models;

namespace Lebsa.Core.Data;

/// <summary>Reads products from the database and changes their price, visibility and stock.</summary>
public class ProductRepository
{
    private readonly Database _database;

    public ProductRepository(Database database)
    {
        _database = database;
    }

    /// <summary>All products (hidden ones too), in shop order, each with its sizes and stock.</summary>
    public List<Product> GetAll()
    {
        using var connection = _database.Open();
        var products = new List<Product>();
        var byId = new Dictionary<string, Product>();
        var categories = new Dictionary<int, Category>();

        using (var command = connection.Command(
            @"SELECT p.id, p.name, p.subtitle, p.price_dt, p.tag, p.is_active, p.image_url, c.id, c.name
              FROM products p JOIN categories c ON c.id = p.category_id
              ORDER BY c.sort_order, p.rowid"))
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                var categoryId = reader.GetInt32(7);
                if (!categories.TryGetValue(categoryId, out var category))
                {
                    category = new Category { Id = categoryId, Name = reader.GetString(8) };
                    categories[categoryId] = category;
                }

                var product = new Product
                {
                    Id = reader.GetString(0),
                    Name = reader.GetString(1),
                    Subtitle = reader.GetString(2),
                    PriceDt = reader.GetInt32(3),
                    Tag = reader.IsDBNull(4) ? null : reader.GetString(4),
                    IsActive = reader.GetInt32(5) == 1,
                    ImageUrl = reader.GetString(6),
                    Category = category
                };
                products.Add(product);
                byId[product.Id] = product;
            }
        }

        using (var command = connection.Command(
            "SELECT product_id, size, stock FROM product_sizes ORDER BY product_id, sort_order"))
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                if (byId.TryGetValue(reader.GetString(0), out var product))
                {
                    product.Sizes.Add(new ProductSize { Size = reader.GetString(1), Stock = reader.GetInt32(2) });
                }
            }
        }

        return products;
    }

    /// <summary>
    /// Sets the stock of one size. <paramref name="expectedStock"/> is the number the admin saw:
    /// if a customer bought something in the meantime the numbers differ and nothing is changed,
    /// so a sale is never overwritten.
    /// </summary>
    public void SetStock(string productId, string size, int expectedStock, int newStock)
    {
        if (newStock < 0) throw new InvalidInputException("Stock cannot be negative.");

        using var connection = _database.Open();
        using var command = connection.Command(
            "UPDATE product_sizes SET stock = $new WHERE product_id = $id AND size = $size AND stock = $expected");
        command.Parameters.AddWithValue("$new", newStock);
        command.Parameters.AddWithValue("$id", productId);
        command.Parameters.AddWithValue("$size", size);
        command.Parameters.AddWithValue("$expected", expectedStock);

        if (command.ExecuteNonQuery() == 0)
            throw new ConflictException(
                "The stock changed in the meantime (a customer may have just ordered). Nothing was saved - try again.");
    }

    /// <summary>Saves the price, visibility and stock edits of one product in a single transaction.</summary>
    public void Update(string productId, ProductUpdate update)
    {
        using var connection = _database.Open();
        using var transaction = connection.BeginTransaction();

        using (var exists = connection.Command("SELECT 1 FROM products WHERE id = $id", transaction))
        {
            exists.Parameters.AddWithValue("$id", productId);
            if (exists.ExecuteScalar() is null) throw new NotFoundException("Product not found.");
        }

        if (update.Price is not null)
        {
            using var command = connection.Command("UPDATE products SET price_dt = $price WHERE id = $id", transaction);
            command.Parameters.AddWithValue("$price", update.Price.Value);
            command.Parameters.AddWithValue("$id", productId);
            command.ExecuteNonQuery();
        }

        if (update.Active is not null)
        {
            using var command = connection.Command("UPDATE products SET is_active = $active WHERE id = $id", transaction);
            command.Parameters.AddWithValue("$active", update.Active.Value ? 1 : 0);
            command.Parameters.AddWithValue("$id", productId);
            command.ExecuteNonQuery();
        }

        foreach (var (size, edit) in update.Stock ?? new Dictionary<string, StockEdit>())
        {
            if (edit.From == edit.To) continue;
            using var command = connection.Command(
                "UPDATE product_sizes SET stock = $to WHERE product_id = $id AND size = $size AND stock = $from", transaction);
            command.Parameters.AddWithValue("$to", edit.To);
            command.Parameters.AddWithValue("$id", productId);
            command.Parameters.AddWithValue("$size", size);
            command.Parameters.AddWithValue("$from", edit.From);
            if (command.ExecuteNonQuery() == 0)
                throw new ConflictException(
                    "The stock changed while you were editing (a customer may have just ordered). " +
                    "The list was reloaded - please try again.");
        }

        transaction.Commit();
    }
}
