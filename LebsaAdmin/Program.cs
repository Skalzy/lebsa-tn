using Lebsa.Core.Data;
using Lebsa.Core.Services;
using LebsaAdmin.UI;
using Microsoft.Data.Sqlite;

// lebsa.tn back-office tool: works on the same lebsa.db as the website.
//
//   dotnet run --project LebsaAdmin
//   dotnet run --project LebsaAdmin -- "D:\lebsa tn\lebsa.db"     (give the database file yourself)

Console.OutputEncoding = System.Text.Encoding.UTF8;

var databasePath = Database.FindDatabase(args.FirstOrDefault());
if (databasePath is null)
{
    Console.WriteLine("Could not find lebsa.db.");
    Console.WriteLine("Start the website once (dotnet run --project LebsaWeb) so the database is created,");
    Console.WriteLine("or give the file: dotnet run --project LebsaAdmin -- \"D:\\lebsa tn\\lebsa.db\"");
    return 1;
}

try
{
    var database = new Database(databasePath);
    var products = new ProductRepository(database);
    var orders = new OrderRepository(database);
    var reports = new ReportService(orders, products);

    Console.WriteLine($"Database: {databasePath}");
    new ConsoleMenu(products, orders, reports).Run();
    return 0;
}
catch (SqliteException error)
{
    Console.WriteLine($"Database error: {error.Message}");
    return 1;
}
finally
{
    SqliteConnection.ClearAllPools();   // release lebsa.db so other programs can use it
}
