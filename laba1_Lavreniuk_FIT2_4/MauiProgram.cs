
using System.IO;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.LifecycleEvents;
using Serilog;
using laba1_Lavreniuk_FIT2_4.Services;
using laba1_Lavreniuk_FIT2_4.Repositories;

#if ANDROID
using Plugin.Firebase.Core.Platforms.Android;
using Plugin.Firebase.Crashlytics;
#endif

namespace laba1_Lavreniuk_FIT2_4
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();

            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if ANDROID
            builder.ConfigureLifecycleEvents(events =>
            {
                events.AddAndroid(android => android.OnCreate((activity, _) =>
                {
                    CrossFirebase.Initialize(activity);
                    CrossFirebaseCrashlytics.Current.SetCrashlyticsCollectionEnabled(true);
                }));
            });
#endif

            // Створення папки для логів
            string logDirectory = Path.Combine(
                FileSystem.AppDataDirectory, "logs");

            Directory.CreateDirectory(logDirectory);

            // Налаштування Serilog
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.Console()
                .WriteTo.File(
                    Path.Combine(logDirectory, "app-.log"),
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 7,
                    shared: true)
                .CreateLogger();

            // Підключення Serilog до ILogger
            builder.Logging.AddSerilog(Log.Logger, dispose: true);

            // Реєстрація сервісів
            builder.Services.AddSingleton<IAppStateService, AppStateService>();
            builder.Services.AddSingleton<IStudentRepository, StudentRepository>();
            builder.Services.AddSingleton<SyncService>();
            builder.Services.AddSingleton<EncryptionService>();

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
