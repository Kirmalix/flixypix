using Microsoft.Data.Sqlite;

namespace FlixyPix.Core;

/// <summary>Shared connection access for catalog modules. The repository owns its lifetime and the admission gate.</summary>
internal sealed class CatalogDatabase(SqliteConnection connection, object gate, Func<bool> isDisposed)
{
    private readonly CatalogCancellation cancellation = new(connection, gate);
    internal IDisposable Cancellation(CancellationToken token) => cancellation.Enter(token);
    internal T Run<T>(CancellationToken token, Func<T> action)
    {
        lock (gate)
        {
            ThrowIfDisposed();
            using var scope = Cancellation(token);
            try { return action(); }
            catch (SqliteException error) when (error.SqliteErrorCode == 9 && token.IsCancellationRequested)
            { throw new OperationCanceledException("Catalog operation cancelled.", error, token); }
        }
    }
    internal SqliteConnection Connection => connection;
    internal object Gate => gate;
    internal void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(isDisposed(), this);
    internal (long Changes, long DataVersion) ChangeStamp(SqliteTransaction? transaction = null)
    {
        using var changes = Command("SELECT total_changes()", transaction);
        using var version = Command("PRAGMA data_version", transaction);
        return (Convert.ToInt64(changes.ExecuteScalar()), Convert.ToInt64(version.ExecuteScalar()));
    }
    // Replace the former unconditional trigger once, without rebuilding existing projections.
    internal void RefreshProjectionTrigger(string name, SqliteTransaction transaction)
    {
        using var probe = Command("SELECT sql FROM sqlite_schema WHERE type='trigger' AND name=$name", transaction, ("$name", name));
        if (probe.ExecuteScalar() is not string sql || sql.Contains("WHEN OLD.document=NEW.document", StringComparison.Ordinal)) return;
        using var drop = Command("DROP TRIGGER " + name, transaction);
        drop.ExecuteNonQuery();
    }

    internal SqliteCommand Command(string sql, SqliteTransaction? transaction, params (string Name, object Value)[] parameters)
    {
        var command = connection.CreateCommand(); command.CommandText = sql; command.Transaction = transaction;
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value);
        return command;
    }
}
