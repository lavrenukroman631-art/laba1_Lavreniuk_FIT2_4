using laba1_Lavreniuk_FIT2_4.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using laba1_Lavreniuk_FIT2_4.Models;
using laba1_Lavreniuk_FIT2_4.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;

namespace laba1_Lavreniuk_FIT2_4.ViewModels;

public class StudentViewModel : INotifyPropertyChanged, IQueryAttributable
{
    public static StudentViewModel? Instance { get; private set; }

    private readonly IStudentRepository _repository;
    private readonly ILogger<StudentViewModel>? _logger;
    private readonly ISessionService _sessionService;
    private Student _student = new();

    public ObservableCollection<Student> Students { get; } = new();

    public bool IsAdministrator =>
        _sessionService.IsInRole(UserRole.Administrator);
    public ICommand AddStudentCommand { get; }
    public ICommand OpenDetailsCommand { get; }
    public ICommand LoadCommand { get; }
    public ICommand DeleteStudentCommand { get; }

    public string FullName
    {
        get => _student.FullName;
        set
        {
            if (_student.FullName != value)
            {
                _student.FullName = value;
                Preferences.Set("FormFullName", value ?? string.Empty);
                OnPropertyChanged();
                ((Command)AddStudentCommand).ChangeCanExecute();
            }
        }
    }

    public string Group
    {
        get => _student.Group;
        set
        {
            if (_student.Group != value)
            {
                _student.Group = value;
                Preferences.Set("FormGroup", value ?? string.Empty);
                OnPropertyChanged();
            }
        }
    }

    public double AverageScore
    {
        get => _student.AverageScore;
        set
        {
            if (_student.AverageScore != value)
            {
                _student.AverageScore = value;
                Preferences.Set("FormAverageScore", value);
                OnPropertyChanged();
            }
        }
    }

    public StudentViewModel(
        IStudentRepository repository,
        ISessionService sessionService,
        ILogger<StudentViewModel>? logger = null)
    {
        Instance = this;
        _repository = repository;
        _logger = logger;
        _sessionService = sessionService;

        _student.FullName = Preferences.Get("FormFullName", string.Empty);
        _student.Group = Preferences.Get("FormGroup", string.Empty);
        _student.AverageScore = Preferences.Get("FormAverageScore", 0.0);

        AddStudentCommand = new Command(
            async () => await AddStudentAsync(),
            CanAddStudent);

        OpenDetailsCommand = new Command<Student>(OpenDetails);

        LoadCommand = new Command(
            async () => await LoadAsync());

        DeleteStudentCommand = new Command<Student>(
            async (student) => await DeleteStudentAsync(student));
    }

    private async Task AddStudentAsync()
    {
        try
        {
            Student newStudent = new()
            {
                FullName = FullName,
                Group = Group,
                AverageScore = AverageScore
            };

            await _repository.SaveAsync(newStudent);
            Students.Add(newStudent);

            _logger?.LogInformation(
                "Студента {FullName} успішно додано",
                newStudent.FullName);

            FullName = string.Empty;
            Group = string.Empty;
            AverageScore = 0;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Помилка під час додавання студента");

            await Shell.Current.DisplayAlert(
                "Помилка",
                "Не вдалося додати студента.",
                "OK");
        }
    }

    private bool CanAddStudent()
    {
        return !string.IsNullOrWhiteSpace(FullName);
    }

    private async void OpenDetails(Student? student)
    {
        if (student == null)
            return;

        try
        {
            _logger?.LogInformation(
                "Відкриття деталей студента {StudentId}",
                student.Id);

            var parameters = new Dictionary<string, object>
            {
                { "SelectedStudent", student }
            };

            await Shell.Current.GoToAsync("studentdetail", parameters);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Помилка відкриття деталей студента");
        }
    }

    private async Task LoadAsync()
    {
        try
        {
            _logger?.LogInformation("Початок завантаження списку студентів");

            var students = await _repository.GetAllAsync();

            Students.Clear();

            foreach (var student in students)
                Students.Add(student);

            _logger?.LogInformation(
                "Список студентів завантажено. Кількість записів: {Count}",
                Students.Count);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Помилка завантаження студентів із бази даних");

            await Shell.Current.DisplayAlert(
                "Помилка",
                "Не вдалося завантажити список студентів.",
                "OK");
        }
    }

    private async Task DeleteStudentAsync(Student? student)
    {
        if (student == null)
            return;
        
        if (!_sessionService.IsInRole(UserRole.Administrator))
        {
            _logger?.LogWarning(
                "Користувач без прав адміністратора спробував видалити студента {StudentId}",
                student.Id);

            await Shell.Current.DisplayAlert(
                "Доступ заборонено",
                "Тільки адміністратор може видаляти записи студентів.",
                "OK");

            return;
        }

        bool confirm = await Shell.Current.DisplayAlert(
            "Видалення студента",
            $"Ви дійсно хочете видалити {student.FullName}?",
            "Так",
            "Ні");

        if (!confirm)
        {
            _logger?.LogInformation(
                "Видалення студента {StudentId} скасовано",
                student.Id);
            return;
        }

        try
        {
            await _repository.DeleteAsync(student);
            Students.Remove(student);

            _logger?.LogInformation(
                "Студента {FullName} успішно видалено",
                student.FullName);
        }
        catch (Exception ex)
        {
            _logger?.LogError(
                ex,
                "Помилка видалення студента {StudentId}",
                student.Id);

            await Shell.Current.DisplayAlert(
                "Помилка",
                "Не вдалося видалити студента.",
                "OK");
        }
    }

    public async void ApplyQueryAttributes(
        IDictionary<string, object> query)
    {
        if (query.TryGetValue("OriginalStudent", out var originalValue)
            && originalValue is Student originalStudent
            && query.TryGetValue("UpdatedStudent", out var updatedValue)
            && updatedValue is Student updatedStudent)
        {
            try
            {
                await _repository.SaveAsync(updatedStudent);

                int index = Students.IndexOf(originalStudent);

                if (index >= 0)
                    Students[index] = updatedStudent;

                _logger?.LogInformation(
                    "Дані студента {StudentId} успішно оновлено",
                    updatedStudent.Id);
            }
            catch (Exception ex)
            {
                _logger?.LogError(
                    ex,
                    "Помилка оновлення студента {StudentId}",
                    updatedStudent.Id);
            }
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged(
        [CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(propertyName));
    }
}
