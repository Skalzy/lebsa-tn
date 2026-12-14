using Microsoft.Data.Sqlite;

namespace Lebsa.Core.Data;

/// <summary>Creates lebsa.db from schema.sql and seed.sql the first time, and upgrades an older database.</summary>
public static class DatabaseInitializer
{
    /// <summary>Returns true if a new database was created.</summary>
    public static bool EnsureReady(string databasePath, string sqlFolder, bool reset = false)
    {
        if (reset)
        {
            SqliteConnection.ClearAllPools();   // let go of the file before deleting it
            if (File.Exists(databasePath)) File.Delete(databasePath);
        }

        if (File.Exists(databasePath))
        {
            Upgrade(databasePath);
            return false;
        }

        try
        {
            using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = databasePath }.ToString());
            connection.Open();   // creates the empty file
            foreach (var name in new[] { "schema.sql", "seed.sql" })
            {
                using var command = connection.CreateCommand();
                command.CommandText = File.ReadAllText(Path.Combine(sqlFolder, name));
                command.ExecuteNonQuery();
            }
        }
        catch
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(databasePath)) File.Delete(databasePath);   // never leave a half-built database behind
            throw;
        }

        SqliteConnection.ClearAllPools();
        return true;
    }

    // A database made before stock tracking has no "stock" column: add it (10 pieces per size).
    private static void Upgrade(string databasePath)
    {
        using var connection = new SqliteConnection(
            new SqliteConnectionStringBuilder { DataSource = databasePath, Mode = SqliteOpenMode.ReadWrite }.ToString());
        connection.Open();

        var hasStock = false;
        using (var command = connection.Command("PRAGMA table_info(product_sizes)"))
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
                if (reader.GetString(1) == "stock") hasStock = true;
        }

        if (!hasStock)
        {
            using var alter = connection.Command(
                "ALTER TABLE product_sizes ADD COLUMN stock INTEGER NOT NULL DEFAULT 10 CHECK (stock >= 0)");
            alter.ExecuteNonQuery();
            Console.WriteLine("Added stock tracking to the existing database (10 pieces per size).");
        }
    }
}
