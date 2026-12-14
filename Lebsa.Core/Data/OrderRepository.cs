using System.Globalization;
using Lebsa.Core.Models;

namespace Lebsa.Core.Data;

/// <summary>Reads and saves orders, and changes their status.</summary>
public class OrderRepository
{
    private readonly Database _database;

    public OrderRepository(Database database)
    {
        _database = database;
    }

    /// <summary>All orders, newest first, optionally only those with one status.</summary>
    public List<Order> GetAll(OrderStatus? status = null)
    {
        var orders = Load(null);
        return status is null ? orders : orders.Where(order => order.Status == status).ToList();
    }

    public Order? GetById(int id) => Load(id).FirstOrDefault();

    private List<Order> Load(int? id)
    {
        using var connection = _database.Open();
        var orders = new List<Order>();
        var byId = new Dictionary<int, Order>();

        using (var command = connection.Command(
            @"SELECT id, full_name, phone, address, governorate, city, postal_code,
                     subtotal_dt, delivery_fee_dt, total_dt, status, created_at
              FROM orders " + (id is null ? "" : "WHERE id = $id ") + "ORDER BY id DESC"))
        {
            if (id is not null) command.Parameters.AddWithValue("$id", id.Value);
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var order = new Order
                {
                    Id = reader.GetInt32(0),
                    Delivery = new DeliveryInfo
                    {
                        FullName = reader.GetString(1),
                        Phone = reader.GetString(2),
                        Address = reader.GetString(3),
                        Governorate = reader.GetString(4),
                        City = reader.GetString(5),
                        PostalCode = reader.GetString(6)
                    },
                    SubtotalDt = reader.GetInt32(7),
                    DeliveryFeeDt = reader.GetInt32(8),
                    TotalDt = reader.GetInt32(9),
                    Status = OrderStatusExtensions.FromDb(reader.GetString(10)),
                    CreatedAt = ParseUtc(reader.GetString(11))
                };
                orders.Add(order);
                byId[order.Id] = order;
            }
        }

        using (var command = connection.Command(
            @"SELECT order_id, product_id, product_name, size, quantity, unit_price_dt
              FROM order_items " + (id is null ? "" : "WHERE order_id = $id ") + "ORDER BY id"))
        {
            if (id is not null) command.Parameters.AddWithValue("$id", id.Value);
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                if (byId.TryGetValue(reader.GetInt32(0), out var order))
                {
                    order.Items.Add(new OrderItem
                    {
                        ProductId = reader.GetString(1),
                        ProductName = reader.GetString(2),
                        Size = reader.GetString(3),
                        Quantity = reader.GetInt32(4),
                        UnitPriceDt = reader.GetInt32(5)
                    });
                }
            }
        }

        return orders;
    }

    /// <summary>
    /// Saves a new order and takes its pieces out of stock. Everything happens in one transaction:
    /// stock, order and items are saved together or not at all. Returns the new order's id.
    /// </summary>
    public int Create(Order order)
    {
        using var connection = _database.Open();
        using var transaction = connection.BeginTransaction();

        foreach (var item in order.Items)
        {
            // "AND stock >= $qty" makes this safe even if two customers buy the last piece at the
            // same moment: the database lets only one of them through.
            using var take = connection.Command(
                "UPDATE product_sizes SET stock = stock - $qty WHERE product_id = $id AND size = $size AND stock >= $qty", transaction);
            take.Parameters.AddWithValue("$qty", item.Quantity);
            take.Parameters.AddWithValue("$id", item.ProductId);
            take.Parameters.AddWithValue("$size", item.Size);

            if (take.ExecuteNonQuery() == 0)
            {
                using var read = connection.Command(
                    "SELECT stock FROM product_sizes WHERE product_id = $id AND size = $size", transaction);
                read.Parameters.AddWithValue("$id", item.ProductId);
                read.Parameters.AddWithValue("$size", item.Size);
                var left = Convert.ToInt32(read.ExecuteScalar() ?? 0);

                var sorry = left == 0
                    ? $"Sorry, {item.ProductName} ({item.Size}) just sold out."
                    : $"Sorry, only {left} left of {item.ProductName} ({item.Size}).";
                throw new ConflictException(sorry + " Please update your cart.");   // leaving the method rolls everything back
            }
        }

        int orderId;
        using (var insert = connection.Command(
            @"INSERT INTO orders (full_name, phone, address, governorate, city, postal_code,
                                  subtotal_dt, delivery_fee_dt, total_dt)
              VALUES ($name, $phone, $address, $governorate, $city, $postal, $subtotal, $fee, $total);
              SELECT last_insert_rowid();", transaction))
        {
            insert.Parameters.AddWithValue("$name", order.Delivery.FullName);
            insert.Parameters.AddWithValue("$phone", order.Delivery.Phone);
            insert.Parameters.AddWithValue("$address", order.Delivery.Address);
            insert.Parameters.AddWithValue("$governorate", order.Delivery.Governorate);
            insert.Parameters.AddWithValue("$city", order.Delivery.City);
            insert.Parameters.AddWithValue("$postal", order.Delivery.PostalCode);
            insert.Parameters.AddWithValue("$subtotal", order.SubtotalDt);
            insert.Parameters.AddWithValue("$fee", order.DeliveryFeeDt);
            insert.Parameters.AddWithValue("$total", order.TotalDt);
            orderId = Convert.ToInt32(insert.ExecuteScalar());
        }

        foreach (var item in order.Items)
        {
            using var insertItem = connection.Command(
                @"INSERT INTO order_items (order_id, product_id, product_name, size, quantity, unit_price_dt)
                  VALUES ($order, $product, $name, $size, $qty, $price)", transaction);
            insertItem.Parameters.AddWithValue("$order", orderId);
            insertItem.Parameters.AddWithValue("$product", item.ProductId);
            insertItem.Parameters.AddWithValue("$name", item.ProductName);
            insertItem.Parameters.AddWithValue("$size", item.Size);
            insertItem.Parameters.AddWithValue("$qty", item.Quantity);
            insertItem.Parameters.AddWithValue("$price", item.UnitPriceDt);
            insertItem.ExecuteNonQuery();
        }

        transaction.Commit();
        return orderId;
    }

    /// <summary>
    /// Changes an order's status. Cancelling an order puts its pieces back in stock; reopening a
    /// cancelled order takes them out again (refused if they were sold in the meantime).
    /// Everything happens in one transaction: it all works, or nothing changes.
    /// </summary>
    public StockChange ChangeStatus(int orderId, OrderStatus newStatus)
    {
        using var connection = _database.Open();
        using var transaction = connection.BeginTransaction();

        string? currentText;
        using (var command = connection.Command("SELECT status FROM orders WHERE id = $id", transaction))
        {
            command.Parameters.AddWithValue("$id", orderId);
            currentText = command.ExecuteScalar() as string;
        }
        if (currentText is null) throw new NotFoundException("Order not found.");

        var wasCancelled = OrderStatusExtensions.FromDb(currentText) == OrderStatus.Cancelled;
        var nowCancelled = newStatus == OrderStatus.Cancelled;
        var stockChange = StockChange.None;

        if (wasCancelled != nowCancelled)
        {
            var lines = new List<(string ProductId, string Name, string Size, int Quantity)>();
            using (var command = connection.Command(
                "SELECT product_id, product_name, size, quantity FROM order_items WHERE order_id = $id", transaction))
            {
                command.Parameters.AddWithValue("$id", orderId);
                using var reader = command.ExecuteReader();
                while (reader.Read())
                    lines.Add((reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetInt32(3)));
            }

            foreach (var line in lines)
            {
                if (nowCancelled)
                {
                    using var put = connection.Command(
                        "UPDATE product_sizes SET stock = stock + $qty WHERE product_id = $id AND size = $size", transaction);
                    put.Parameters.AddWithValue("$qty", line.Quantity);
                    put.Parameters.AddWithValue("$id", line.ProductId);
                    put.Parameters.AddWithValue("$size", line.Size);
                    put.ExecuteNonQuery();
                }
                else
                {
                    using var take = connection.Command(
                        "UPDATE product_sizes SET stock = stock - $qty WHERE product_id = $id AND size = $size AND stock >= $qty", transaction);
                    take.Parameters.AddWithValue("$qty", line.Quantity);
                    take.Parameters.AddWithValue("$id", line.ProductId);
                    take.Parameters.AddWithValue("$size", line.Size);
                    if (take.ExecuteNonQuery() == 0)
                        throw new ConflictException(
                            $"Not enough stock left of {line.Name} ({line.Size}) to reopen this order.");
                }
            }
            stockChange = nowCancelled ? StockChange.Returned : StockChange.TakenAgain;
        }

        using (var command = connection.Command("UPDATE orders SET status = $status WHERE id = $id", transaction))
        {
            command.Parameters.AddWithValue("$status", newStatus.ToDb());
            command.Parameters.AddWithValue("$id", orderId);
            command.ExecuteNonQuery();
        }

        transaction.Commit();
        return stockChange;
    }

    // The database stores times in UTC ("2026-11-29 22:07:12").
    private static DateTime ParseUtc(string text) =>
        DateTime.SpecifyKind(DateTime.Parse(text, CultureInfo.InvariantCulture), DateTimeKind.Utc);
}
