using Microsoft.Data.Sqlite;

namespace Lebsa.Core.Data;

/// <summary>Knows where lebsa.db is and opens connections to it.</summary>
public class Database
{
    public string FilePath { get; }

    public Database(string filePath)
    {
        FilePath = filePath;
    }

    public SqliteConnection Open()
    {
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = FilePath,
            Mode = SqliteOpenMode.ReadWrite,   // never create an empty database by mistake
            ForeignKeys = true
        };
        var connection = new SqliteConnection(builder.ToString());
        connection.Open();
        return connection;
    }

    /// <summary>
    /// Finds lebsa.db: the path given on the command line, else the LEBSA_DB setting,
    /// else the first lebsa.db found going up from the program's folder.
    /// </summary>
    public static string? FindDatabase(string? requested)
    {
        if (!string.IsNullOrWhiteSpace(requested))
            return File.Exists(requested) ? Path.GetFullPath(requested) : null;

        var fromEnvironment = Environment.GetEnvironmentVariable("LEBSA_DB");
        if (!string.IsNullOrWhiteSpace(fromEnvironment))
            return File.Exists(fromEnvironment) ? Path.GetFullPath(fromEnvironment) : null;

        foreach (var start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            for (var folder = new DirectoryInfo(start); folder != null; folder = folder.Parent)
            {
                var candidate = Path.Combine(folder.FullName, "lebsa.db");
                if (File.Exists(candidate)) return candidate;
            }
        }
        return null;
    }
}
