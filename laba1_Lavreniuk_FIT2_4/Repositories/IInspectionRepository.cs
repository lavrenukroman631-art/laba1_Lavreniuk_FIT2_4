using laba1_Lavreniuk_FIT2_4.Models;

namespace laba1_Lavreniuk_FIT2_4.Repositories;

public interface IInspectionRepository
{
    Task<List<WagonInspection>> GetAllAsync();

    Task<WagonInspection?> GetByIdAsync(int id);

    Task<int> SaveAsync(WagonInspection inspection);

    Task<int> DeleteAsync(WagonInspection inspection);
}