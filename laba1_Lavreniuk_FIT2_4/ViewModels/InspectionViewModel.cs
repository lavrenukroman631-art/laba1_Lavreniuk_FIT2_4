using laba1_Lavreniuk_FIT2_4.Models;
using laba1_Lavreniuk_FIT2_4.Repositories;
using laba1_Lavreniuk_FIT2_4.Services;
using Microsoft.Maui.Devices.Sensors;
using Microsoft.Maui.Media;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace laba1_Lavreniuk_FIT2_4.ViewModels;

public class InspectionViewModel : INotifyPropertyChanged
{
    private readonly IAccelerometer _accelerometer;
    private bool _isAccelerometerListening;
    private bool _isProcessingShake;
    private DateTime _lastShakeTime = DateTime.MinValue;
    private readonly IMediaPicker _mediaPicker;
    private readonly IGeolocation _geolocation;
    private readonly IPermissionService _permissionService;
    private readonly IInspectionRepository _repository;
    private readonly IConnectivity _connectivity;
    private readonly SyncService _syncService;

    private string _connectionStatus = "Перевірка з'єднання...";
    private string _wagonNumber = string.Empty;
    private string _defectDescription = string.Empty;
    private string? _photoPath;
    private double? _latitude;
    private double? _longitude;
    public string ConnectionStatus
    {
        get => _connectionStatus;
        set => SetProperty(ref _connectionStatus, value);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string WagonNumber
    {
        get => _wagonNumber;
        set => SetProperty(ref _wagonNumber, value);
    }

    public string DefectDescription
    {
        get => _defectDescription;
        set => SetProperty(ref _defectDescription, value);
    }

    public string? PhotoPath
    {
        get => _photoPath;
        set => SetProperty(ref _photoPath, value);
    }

    public double? Latitude
    {
        get => _latitude;
        set => SetProperty(ref _latitude, value);
    }

    public double? Longitude
    {
        get => _longitude;
        set => SetProperty(ref _longitude, value);
    }

    public ICommand TakePhotoCommand { get; }
    public ICommand GetLocationCommand { get; }
    public ICommand SaveCommand { get; }
    public ObservableCollection<WagonInspection> Inspections { get; } = new();

    public InspectionViewModel(
        IMediaPicker mediaPicker,
        IGeolocation geolocation,
        IPermissionService permissionService,
        IInspectionRepository repository,
        IAccelerometer accelerometer,
        IConnectivity connectivity,
        SyncService syncService)
    {
        _mediaPicker = mediaPicker;
        _geolocation = geolocation;
        _permissionService = permissionService;
        _repository = repository;
        _accelerometer = accelerometer;
        _connectivity = connectivity;
        _connectivity.ConnectivityChanged += OnConnectivityChanged;
        UpdateConnectionStatus();

        TakePhotoCommand = new Command(async () => await TakePhotoAsync());
        GetLocationCommand = new Command(async () => await GetLocationAsync());
        SaveCommand = new Command(async () => await SaveAsync());
        _ = LoadInspectionsAsync();
        _syncService = syncService;
    }
    private async Task LoadInspectionsAsync()
    {
        var inspections = await _repository.GetAllAsync();

        MainThread.BeginInvokeOnMainThread(() =>
        {
            Inspections.Clear();

            foreach (var inspection in inspections)
            {
                Inspections.Add(inspection);
            }
        });
    }
    private bool SetProperty<T>(
        ref T backingStore,
        T value,
        [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(backingStore, value))
            return false;

        backingStore = value;
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(propertyName));

        return true;
    }


    private async Task TakePhotoAsync()
    {
        try
        {
            string action = await Shell.Current.DisplayActionSheet(
                "Виберіть джерело фотографії",
                "Скасувати",
                null,
                "Зробити фото",
                "Вибрати з галереї");

            if (action == "Скасувати" || action == null)
            {
                Serilog.Log.Information("Користувач скасував вибір фотографії.");
                return;
            }

            FileResult? photo = null;

            if (action == "Зробити фото")
            {
                bool hasPermission =
                    await _permissionService.EnsureAsync<Permissions.Camera>();

                if (!hasPermission)
                {
                    Serilog.Log.Warning("Відмовлено в дозволі на використання камери.");
                    return;
                }

                photo = await _mediaPicker.CapturePhotoAsync();
            }
            else if (action == "Вибрати з галереї")
            {
                photo = await _mediaPicker.PickPhotoAsync();
            }

            if (photo == null)
            {
                Serilog.Log.Information("Користувач скасував зйомку або вибір фотографії.");
                return;
            }

            string folder = Path.Combine(
                FileSystem.AppDataDirectory,
                "Photos");

            Directory.CreateDirectory(folder);

            string fileName = $"{Guid.NewGuid()}.jpg";
            string filePath = Path.Combine(folder, fileName);

            using var source = await photo.OpenReadAsync();
            using var destination = File.Create(filePath);

            await source.CopyToAsync(destination);

            PhotoPath = filePath;

            Serilog.Log.Information("Фотографію збережено: {FilePath}", filePath);

            await Shell.Current.DisplayAlert(
                "Готово",
                "Фотографію успішно збережено!",
                "OK");
        }
        catch (FeatureNotSupportedException ex)
        {
            Serilog.Log.Warning(ex, "Камера або вибір фотографій не підтримуються пристроєм.");

            await Shell.Current.DisplayAlert(
                "Помилка",
                "Ця функція не підтримується пристроєм.",
                "OK");
        }
        catch (PermissionException ex)
        {
            Serilog.Log.Warning(ex, "Відсутній дозвіл на доступ до камери або фотографій.");

            await Shell.Current.DisplayAlert(
                "Помилка",
                "Немає необхідного дозволу.",
                "OK");
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Не вдалося отримати або зберегти фотографію.");

            await Shell.Current.DisplayAlert(
                "Помилка",
                $"Не вдалося отримати фотографію: {ex.Message}",
                "OK");
        }
    }



    private async Task GetLocationAsync()
    {
        try
        {
            bool hasPermission =
                await _permissionService.EnsureAsync<Permissions.LocationWhenInUse>();

            if (!hasPermission)
            {
                Serilog.Log.Warning("Відмовлено в дозволі на геолокацію.");

                await Shell.Current.DisplayAlert(
                    "Доступ заборонено",
                    "Для отримання координат потрібен дозвіл на геолокацію.",
                    "OK");
                return;
            }

            var location = await _geolocation.GetLocationAsync(
                new GeolocationRequest(
                    GeolocationAccuracy.Medium,
                    TimeSpan.FromSeconds(10)));

            if (location == null)
            {
                Serilog.Log.Warning("Не вдалося визначити місцезнаходження: координати відсутні.");

                await Shell.Current.DisplayAlert(
                    "Помилка",
                    "Не вдалося визначити місцезнаходження.",
                    "OK");
                return;
            }

            Latitude = location.Latitude;
            Longitude = location.Longitude;

            Serilog.Log.Information(
                "Отримано координати: широта {Latitude}, довгота {Longitude}",
                Latitude, Longitude);

            await Shell.Current.DisplayAlert(
                "Геолокація",
                $"Широта: {Latitude}\nДовгота: {Longitude}",
                "OK");
        }
        catch (FeatureNotEnabledException ex)
        {
            Serilog.Log.Warning(ex, "GPS вимкнено на пристрої.");

            await Shell.Current.DisplayAlert(
                "GPS вимкнено",
                "Увімкніть геолокацію на пристрої.",
                "OK");
        }
        catch (PermissionException ex)
        {
            Serilog.Log.Warning(ex, "Відсутній дозвіл на отримання геолокації.");

            await Shell.Current.DisplayAlert(
                "Помилка",
                "Немає дозволу на отримання геолокації.",
                "OK");
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Не вдалося отримати координати.");

            await Shell.Current.DisplayAlert(
                "Помилка",
                $"Не вдалося отримати координати: {ex.Message}",
                "OK");
        }
    }


    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(WagonNumber))
        {
            await Shell.Current.DisplayAlert(
                "Помилка",
                "Введіть номер об'єкта.",
                "OK");
            return;
        }

        var inspection = new WagonInspection
        {
            WagonNumber = WagonNumber,
            InspectionDate = DateTime.Now,
            DefectDescription = DefectDescription,
            PhotoPath = PhotoPath,
            Latitude = Latitude,
            Longitude = Longitude
        };

        await _repository.SaveAsync(inspection);
        Serilog.Log.Information(
            "Створено запис огляду. ID: {Id}, об'єкт: {WagonNumber}",
            inspection.Id,
            inspection.WagonNumber);
        
        Inspections.Insert(0, inspection);

        await Shell.Current.DisplayAlert(
            "Успіх",
            "Запис успішно збережено!",
            "OK");

        WagonNumber = string.Empty;
        DefectDescription = string.Empty;
        PhotoPath = null;
        Latitude = null;
        Longitude = null;
    }

    public void StartAccelerometer()
    {
        if (!_accelerometer.IsSupported)
        {
            Serilog.Log.Warning("Акселерометр не підтримується.");
            return;
        }

        if (_isAccelerometerListening)
            return;

        try
        {
            _accelerometer.ReadingChanged += OnAccelerometerReadingChanged;
            _accelerometer.Start(SensorSpeed.UI);

            _isAccelerometerListening = true;

            Serilog.Log.Information("Акселерометр запущено.");
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Не вдалося запустити акселерометр.");
        }
    }

    public void StopAccelerometer()
    {
        if (!_isAccelerometerListening)
            return;

        _accelerometer.ShakeDetected -= OnShakeDetected;
        _accelerometer.Stop();

        _isAccelerometerListening = false;
    }

    private double _lastX;
    private double _lastY;
    private double _lastZ;
    private bool _hasPreviousReading;

    private void OnAccelerometerReadingChanged(
        object? sender,
        AccelerometerChangedEventArgs e)
    {
        var acceleration = e.Reading.Acceleration;

        if (_hasPreviousReading)
        {
            double change = Math.Sqrt(
                Math.Pow(acceleration.X - _lastX, 2) +
                Math.Pow(acceleration.Y - _lastY, 2) +
                Math.Pow(acceleration.Z - _lastZ, 2));

            if (change > 0.8)
            {
                MainThread.BeginInvokeOnMainThread(
                    () => OnShakeDetected(sender, EventArgs.Empty));
            }
        }

        _lastX = acceleration.X;
        _lastY = acceleration.Y;
        _lastZ = acceleration.Z;
        _hasPreviousReading = true;
    }
    private async void OnShakeDetected(object? sender, EventArgs e)
    {
        if (_isProcessingShake ||
            (DateTime.Now - _lastShakeTime).TotalSeconds < 3)
            return;

        _isProcessingShake = true;
        _lastShakeTime = DateTime.Now;

        try
        {
            var inspection = new WagonInspection
            {
                WagonNumber = "INC-" + DateTime.Now.ToString("HHmmss"),
                InspectionDate = DateTime.Now,
                DefectDescription =
                    "Автоматично створений інцидент після струшування пристрою"
            };

            await _repository.SaveAsync(inspection);

            Serilog.Log.Warning(
                "Автоматично створено інцидент після струшування. ID: {Id}",
                inspection.Id);

            MainThread.BeginInvokeOnMainThread(() =>
            {
                Inspections.Insert(0, inspection);
            });
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Помилка створення інциденту сенсором.");
        }
        finally
        {
            _isProcessingShake = false;
        }
    }

    private void UpdateConnectionStatus()
    {
        ConnectionStatus = _connectivity.NetworkAccess == NetworkAccess.Internet
            ? "Є підключення до інтернету"
            : "Немає підключення до інтернету";
    }
    private async void OnConnectivityChanged(object? sender, ConnectivityChangedEventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            UpdateConnectionStatus();
        });

        if(e.NetworkAccess == NetworkAccess.Internet)
{
            Serilog.Log.Information("Інтернет відновлено. Запуск синхронізації.");

            try
            {
                await _syncService.SyncPendingChangesAsync();
                Serilog.Log.Information("Синхронізацію завершено.");
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "Помилка автоматичної синхронізації.");
            }
        }
        else
        {
            Serilog.Log.Warning("Інтернет-з'єднання втрачено.");
        }
    }
}