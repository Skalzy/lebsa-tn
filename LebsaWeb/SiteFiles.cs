using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;

namespace LebsaWeb;

/// <summary>Which files of the site folder the browser may download, and where the shop lives.</summary>
public static class SiteFiles
{
    /// <summary>The address of the shop: http://localhost:8000/lebsa.tn</summary>
    public const string HomePath = "/lebsa.tn";

    // Only these file types are served, so lebsa.db, the .sql files and the C# code can never be downloaded.
    private static readonly HashSet<string> PublicExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".html", ".js", ".css", ".webp", ".avif", ".png", ".jpg", ".jpeg", ".svg", ".ico"
    };

    /// <summary>The folder that holds store.html (found by going up from the program's folder).</summary>
    public static string? FindRoot()
    {
        foreach (var start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            for (var folder = new DirectoryInfo(start); folder != null; folder = folder.Parent)
            {
                if (File.Exists(Path.Combine(folder.FullName, "store.html"))) return folder.FullName;
            }
        }
        return null;
    }

    public static void UseSite(this WebApplication app, string siteRoot)
    {
        app.Use(async (context, next) =>
        {
            var path = context.Request.Path.Value ?? "/";

            if (path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase))
            {
                await next();
                return;
            }

            // The shop lives at /lebsa.tn: send the other addresses there.
            if (path is "/" or "/store.html" || path.Equals(HomePath + "/", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.Redirect(HomePath);
                return;
            }

            if (path.Equals(HomePath, StringComparison.OrdinalIgnoreCase))
            {
                context.Request.Path = "/store.html";   // the file behind the address
                await next();
                return;
            }

            // Anything else must be one file of the site folder with an allowed extension.
            var name = path.TrimStart('/');
            if (name.Contains('/') || name.Contains('\\') || name.StartsWith('.') ||
                !PublicExtensions.Contains(Path.GetExtension(name)))
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            await next();
        });

        var contentTypes = new FileExtensionContentTypeProvider();
        contentTypes.Mappings[".avif"] = "image/avif";

        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(siteRoot),
            ContentTypeProvider = contentTypes
        });
    }
}
