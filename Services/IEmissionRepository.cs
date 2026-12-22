using CarbonTracker.Models;

namespace CarbonTracker.Services;

// What storage promises. The ViewModel only knows this interface.
public interface IEmissionRepository
{
    Task<IReadOnlyList<EmissionRecord>> GetAllAsync();
    Task<int> SaveAsync(EmissionRecord record);
    Task DeleteAsync(int id);
}
