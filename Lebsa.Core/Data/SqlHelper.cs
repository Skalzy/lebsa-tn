using Microsoft.Data.Sqlite;

namespace Lebsa.Core.Data;

internal static class SqlHelper
{
    /// <summary>Creates a command for the connection, inside the transaction if there is one.</summary>
    public static SqliteCommand Command(this SqliteConnection connection, string sql, SqliteTransaction? transaction = null)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Transaction = transaction;
        return command;
    }
}
