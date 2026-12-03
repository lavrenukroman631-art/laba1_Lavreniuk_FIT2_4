using laba1_Lavreniuk_FIT2_4.Models;
using SQLite;

namespace laba1_Lavreniuk_FIT2_4.Repositories;

public class InspectionRepository : IInspectionRepository
{
    private readonly SQLiteAsyncConnection _database;

    public InspectionRepository()
    {
        string dbPath = Path.Combine(
            FileSystem.AppDataDirectory,
            "inspections.db3");

        _database = new SQLiteAsyncConnection(dbPath);
        _database.CreateTableAsync<WagonInspection>().Wait();
    }

    public Task<List<WagonInspection>> GetAllAsync()
    {
        return _database.Table<WagonInspection>()
            .OrderByDescending(x => x.InspectionDate)
            .ToListAsync();
    }

    public async Task<WagonInspection?> GetByIdAsync(int id)
    {
        return await _database.Table<WagonInspection>()
            .Where(x => x.Id == id)
            .FirstOrDefaultAsync();
    }

    public Task<int> SaveAsync(WagonInspection inspection)
    {
        if (inspection.Id == 0)
            return _database.InsertAsync(inspection);

        return _database.UpdateAsync(inspection);
    }

    public Task<int> DeleteAsync(WagonInspection inspection)
    {
        return _database.DeleteAsync(inspection);
    }
}