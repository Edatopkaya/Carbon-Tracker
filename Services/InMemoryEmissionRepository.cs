using CarbonTracker.Models;

namespace CarbonTracker.Services;

// Temporary storage: everything is lost when the app closes.
// The app now uses SqliteEmissionRepository; this one stays for comparison.
public class InMemoryEmissionRepository : IEmissionRepository
{
    private readonly List<EmissionRecord> _records = [];
    private int _nextId = 1;

    public Task<IReadOnlyList<EmissionRecord>> GetAllAsync()
    {
        IReadOnlyList<EmissionRecord> ordered = _records
            .OrderByDescending(r => r.InvoiceDate)
            .ToList();

        return Task.FromResult(ordered);
    }

    public Task<int> SaveAsync(EmissionRecord record)
    {
        if (record.Id == 0)
        {
            record.Id = _nextId++;
            _records.Add(record);
        }
        else
        {
            int index = _records.FindIndex(r => r.Id == record.Id);
            if (index >= 0) _records[index] = record;
        }

        return Task.FromResult(record.Id);
    }

    public Task DeleteAsync(int id)
    {
        _records.RemoveAll(r => r.Id == id);
        return Task.CompletedTask;
    }
}
