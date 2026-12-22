using CarbonTracker.Models;

namespace CarbonTracker.Services;

public interface IEmissionRepository
{
    Task<IReadOnlyList<EmissionRecord>> GetAllAsync();
    Task<int> SaveAsync(EmissionRecord record);
    Task DeleteAsync(int id);
}
