using laba1_Lavreniuk_FIT2_4.Views;
using System.IO;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.LifecycleEvents;
using Serilog;
using laba1_Lavreniuk_FIT2_4.Services;
using laba1_Lavreniuk_FIT2_4.Repositories;
using Plugin.Maui.Biometric;
#if ANDROID
using Plugin.Firebase.Core.Platforms.Android;
using Plugin.Firebase.Crashlytics;
#endif
using Microsoft.Maui.Media;
using Microsoft.Maui.Devices.Sensors;
using Microsoft.Maui.Networking;
using laba1_Lavreniuk_FIT2_4.ViewModels;
using Microsoft.Maui.Controls.Hosting;

namespace laba1_Lavreniuk_FIT2_4
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();

            builder
                .UseMauiApp<App>()
            #if ANDROID
                .UseMauiMaps()
            #endif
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

          
            string logDirectory = Path.Combine(
                FileSystem.AppDataDirectory, "logs");

            Directory.CreateDirectory(logDirectory);

        
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.Console()
                .WriteTo.File(
                    Path.Combine(logDirectory, "app-.log"),
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 7,
                    shared: true)
                .CreateLogger();

         
            builder.Logging.AddSerilog(Log.Logger, dispose: true);

           
            builder.Services.AddSingleton<IAppStateService, AppStateService>();
            builder.Services.AddSingleton<IStudentRepository, StudentRepository>();
            builder.Services.AddSingleton<SyncService>();
            builder.Services.AddSingleton<EncryptionService>();
            builder.Services.AddSingleton<ISessionService, SessionService>();
            builder.Services.AddSingleton<IAuthService, AuthService>();
            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<AppShell>();
            builder.Services.AddSingleton<IBiometric>(
                BiometricAuthenticationService.Default);
            builder.Services.AddSingleton<CertificatePinningService>();
            builder.Services.AddSingleton<IPermissionService, PermissionService>();
            builder.Services.AddSingleton<IInspectionRepository, InspectionRepository>();
            builder.Services.AddTransient<InspectionViewModel>();
            builder.Services.AddTransient<InspectionPage>();
            builder.Services.AddTransient<MapPage>();

            builder.Services.AddSingleton<IMediaPicker>(MediaPicker.Default);
            builder.Services.AddSingleton<IGeolocation>(Geolocation.Default);
            builder.Services.AddSingleton<IAccelerometer>(Accelerometer.Default);
            builder.Services.AddSingleton<IConnectivity>(Connectivity.Current);

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
