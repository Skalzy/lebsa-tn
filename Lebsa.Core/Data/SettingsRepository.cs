using Lebsa.Core.Models;

namespace Lebsa.Core.Data;

/// <summary>Reads the shop settings (currency, delivery fee, free-delivery limit).</summary>
public class SettingsRepository
{
    private readonly Database _database;

    public SettingsRepository(Database database)
    {
        _database = database;
    }

    public ShopSettings Load()
    {
        using var connection = _database.Open();
        var values = new Dictionary<string, string>();
        using var command = connection.Command("SELECT key, value FROM settings");
        using var reader = command.ExecuteReader();
        while (reader.Read()) values[reader.GetString(0)] = reader.GetString(1);

        return new ShopSettings
        {
            Currency = values.GetValueOrDefault("currency", "DT"),
            DeliveryFeeDt = int.Parse(values["delivery_fee_dt"]),
            FreeDeliveryFromDt = int.Parse(values["free_delivery_from_dt"])
        };
    }
}
