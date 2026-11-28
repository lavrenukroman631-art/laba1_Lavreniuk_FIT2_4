
using System.Text.Json;
using laba1_Lavreniuk_FIT2_4.Models;
using laba1_Lavreniuk_FIT2_4.Services;
using Microsoft.Maui.Networking;
using Microsoft.Extensions.Logging;
using SQLite;

namespace laba1_Lavreniuk_FIT2_4.Repositories;

public class StudentRepository : IStudentRepository
{
    private readonly SQLiteAsyncConnection _database;
    private readonly Task _initialization;
    private readonly EncryptionService _encryptionService;
    private readonly ILogger<StudentRepository> _logger;

    public StudentRepository(
        EncryptionService encryptionService,
        ILogger<StudentRepository> logger)
    {
        _encryptionService = encryptionService;
        _logger = logger;

        string dbPath = Path.Combine(
            FileSystem.AppDataDirectory,
            "students.db3");

        _database = new SQLiteAsyncConnection(dbPath);

        _logger.LogInformation("StudentRepository створено.");

        _initialization = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        try
        {
            _logger.LogInformation("Ініціалізація бази даних.");

            await _database.CreateTableAsync<Student>();
            await _database.CreateTableAsync<SyncQueueItem>();

            _logger.LogInformation("Базу даних успішно ініціалізовано.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Помилка ініціалізації бази даних.");
            throw;
        }
    }

    public async Task<List<Student>> GetAllAsync()
    {
        try
        {
            await _initialization;

            _logger.LogInformation("Початок завантаження студентів.");

            var students = await _database.Table<Student>().ToListAsync();

            foreach (var student in students)
            {
                student.FullName = await _encryptionService.DecryptAsync(
                    student.FullNameEncrypted);
            }

            _logger.LogInformation(
                "Завантажено студентів: {Count}.", students.Count);

            return students;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Помилка завантаження студентів.");
            throw;
        }
    }

    public async Task<Student?> GetByIdAsync(int id)
    {
        try
        {
            await _initialization;

            _logger.LogDebug("Пошук студента за ID: {StudentId}.", id);

            var student = await _database.FindAsync<Student>(id);

            if (student != null)
            {
                student.FullName = await _encryptionService.DecryptAsync(
                    student.FullNameEncrypted);

                _logger.LogInformation(
                    "Студента з ID {StudentId} знайдено.", id);
            }
            else
            {
                _logger.LogWarning(
                    "Студента з ID {StudentId} не знайдено.", id);
            }

            return student;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex, "Помилка пошуку студента з ID {StudentId}.", id);
            throw;
        }
    }

    
    public async Task<int> SaveAsync(Student student)
    {
        try
        {
            await _initialization;

            bool isNew = student.Id == 0;

            _logger.LogInformation(
                "Початок {Operation} студента.",
                isNew ? "створення" : "оновлення");

            student.FullNameEncrypted =
                await _encryptionService.EncryptAsync(student.FullName);

            int result;

            if (isNew)
                result = await _database.InsertAsync(student);
            else
                result = await _database.UpdateAsync(student);

            _logger.LogInformation(
                "Студента успішно {Operation}. ID: {StudentId}.",
                isNew ? "додано" : "оновлено",
                student.Id);

            if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
            {
                _logger.LogWarning(
                    "Немає підключення до Інтернету. Операція буде додана до черги.");

                await AddToQueueAsync(
                    isNew ? "Insert" : "Update",
                    student);
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Помилка збереження студента.");
            throw;
        }
    }

    public async Task<int> DeleteAsync(Student student)
    {
        try
        {
            await _initialization;

            _logger.LogInformation(
                "Початок видалення студента. ID: {StudentId}.",
                student.Id);

            int result = await _database.DeleteAsync(student);

            _logger.LogInformation(
                "Студента видалено. ID: {StudentId}.",
                student.Id);

            if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
            {
                _logger.LogWarning(
                    "Немає підключення до Інтернету. Видалення буде додано до черги.");

                await AddToQueueAsync("Delete", student);
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Помилка видалення студента.");
            throw;
        }
    }

    private async Task AddToQueueAsync(string operation, Student student)
    {
        try
        {
            var queueItem = new SyncQueueItem
            {
                EntityType = "Student",
                Operation = operation,
                PayloadJson = JsonSerializer.Serialize(student),
                CreatedAt = DateTime.Now
            };

            await _database.InsertAsync(queueItem);

            _logger.LogInformation(
                "Операцію {Operation} додано до черги синхронізації.",
                operation);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex, "Помилка додавання операції {Operation} до черги.",
                operation);
            throw;
        }
    }

    public async Task<List<SyncQueueItem>> GetPendingChangesAsync()
    {
        try
        {
            await _initialization;

            var items = await _database.Table<SyncQueueItem>()
                .OrderBy(item => item.CreatedAt)
                .ToListAsync();

            _logger.LogInformation(
                "Отримано операцій з черги синхронізації: {Count}.",
                items.Count);

            return items;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex, "Помилка отримання черги синхронізації.");
            throw;
        }
    }

    public async Task RemoveFromQueueAsync(SyncQueueItem item)
    {
        try
        {
            await _initialization;

            await _database.DeleteAsync(item);

            _logger.LogInformation(
                "Операцію ID {QueueItemId} видалено з черги.",
                item.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex, "Помилка видалення операції з черги.");
            throw;
        }
    }
}
