using CarbonTracker.Models;
using SQLite;

namespace CarbonTracker.Services;

// Keeps the records in a file. Errors are not caught here:
// the ViewModel decides what the user sees.
public class SqliteEmissionRepository : IEmissionRepository
{
    private const SQLiteOpenFlags Flags =
        SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache;

    private readonly string _databasePath;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private SQLiteAsyncConnection? _connection;

    public SqliteEmissionRepository(string databasePath)
    {
        _databasePath = databasePath;
    }

    // Opens the database once, the first time it is needed.
    private async Task<SQLiteAsyncConnection> ConnectAsync()
    {
        if (_connection is not null) return _connection;

        await _gate.WaitAsync();
        try
        {
            if (_connection is not null) return _connection;

            var connection = new SQLiteAsyncConnection(_databasePath, Flags);
            await connection.CreateTableAsync<EmissionRecord>();

            _connection = connection;
            return _connection;
        }
        finally { _gate.Release(); }
    }

    public async Task<IReadOnlyList<EmissionRecord>> GetAllAsync()
    {
        var db = await ConnectAsync();

        return await db.Table<EmissionRecord>()
            .OrderByDescending(r => r.InvoiceDate)
            .ToListAsync();
    }

    public async Task<int> SaveAsync(EmissionRecord record)
    {
        var db = await ConnectAsync();

        if (record.Id == 0) await db.InsertAsync(record);
        else await db.UpdateAsync(record);

        return record.Id;
    }

    public async Task DeleteAsync(int id)
    {
        var db = await ConnectAsync();
        await db.DeleteAsync<EmissionRecord>(id);
    }
}
