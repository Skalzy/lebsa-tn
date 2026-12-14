using Lebsa.Core;
using Lebsa.Core.Data;
using Lebsa.Core.Services;
using LebsaWeb;

// lebsa.tn website, written in C# (ASP.NET Core).
//
//   dotnet run --project LebsaWeb            then open  http://localhost:8000/lebsa.tn
//   dotnet run --project LebsaWeb -- --reset start again from a fresh database
//
// Settings (optional):  PORT   LEBSA_ADMIN_PASSWORD   LEBSA_DB

var siteRoot = SiteFiles.FindRoot();
if (siteRoot is null)
{
    Console.WriteLine("Could not find the website files (store.html).");
    return 1;
}

var databaseSetting = Environment.GetEnvironmentVariable("LEBSA_DB");
var databasePath = string.IsNullOrWhiteSpace(databaseSetting)
    ? Path.Combine(siteRoot, "lebsa.db")
    : Path.GetFullPath(databaseSetting);
var port = int.TryParse(Environment.GetEnvironmentVariable("PORT"), out var chosenPort) ? chosenPort : 8000;
var passwordSetting = Environment.GetEnvironmentVariable("LEBSA_ADMIN_PASSWORD");
var admin = new AdminOptions(string.IsNullOrEmpty(passwordSetting) ? "admin123" : passwordSetting);

if (DatabaseInitializer.EnsureReady(databasePath, siteRoot, reset: args.Contains("--reset")))
    Console.WriteLine("Created a new database: lebsa.db");

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args.Where(argument => argument != "--reset").ToArray()
});
builder.WebHost.UseUrls($"http://127.0.0.1:{port}");                              // this computer only
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 20_000);
builder.Logging.SetMinimumLevel(LogLevel.Warning);

builder.Services.AddSingleton(new Database(databasePath));
builder.Services.AddSingleton<ProductRepository>();
builder.Services.AddSingleton<OrderRepository>();
builder.Services.AddSingleton<SettingsRepository>();
builder.Services.AddSingleton<OrderService>();
builder.Services.AddSingleton<CatalogService>();
builder.Services.AddSingleton(admin);

var app = builder.Build();

// Turns errors into JSON answers like {"error": "..."} with the right HTTP status.
app.Use(async (context, next) =>
{
    context.Response.Headers.CacheControl = "no-cache";
    context.Response.Headers.XContentTypeOptions = "nosniff";

    async Task Fail(int status, string message)
    {
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new ErrorDto(message));
    }

    try
    {
        await next();
    }
    catch (ShopException error)
    {
        await Fail(error switch
        {
            NotFoundException => StatusCodes.Status404NotFound,
            ConflictException => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest
        }, error.Message);
    }
    catch (BadHttpRequestException error)
    {
        await Fail(error.StatusCode, error.StatusCode == 413 ? "Request too large." : "Bad request.");
    }
    catch (Exception error)
    {
        Console.WriteLine(error);
        await Fail(StatusCodes.Status500InternalServerError, "Something went wrong on the server.");
    }
});

app.UseSite(siteRoot);
app.MapShopEndpoints();

app.Lifetime.ApplicationStarted.Register(() =>
{
    Console.WriteLine($"lebsa.tn is running:  http://localhost:{port}{SiteFiles.HomePath}");
    Console.WriteLine($"Admin page:           http://localhost:{port}/admin.html");
    if (admin.IsDefault)
        Console.WriteLine("Admin password:       admin123  (default - change it with LEBSA_ADMIN_PASSWORD)");
    Console.WriteLine("Press Ctrl+C to stop.");
});

try
{
    app.Run();
    return 0;
}
catch (IOException error)
{
    Console.WriteLine($"Could not start the server: {error.Message}");
    Console.WriteLine("Is another copy of the website already running? Close it, or use another port:");
    Console.WriteLine("  $env:PORT = 8001");
    return 1;
}
