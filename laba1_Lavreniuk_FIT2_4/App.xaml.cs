using System.Diagnostics;
using Serilog;
using laba1_Lavreniuk_FIT2_4.Services;
using laba1_Lavreniuk_FIT2_4.Views;

namespace laba1_Lavreniuk_FIT2_4
{
    public partial class App : Application
    {
        private readonly IAppStateService _appStateService;
        private readonly LoginPage _loginPage;

        public App(
            IAppStateService appStateService,
            LoginPage loginPage)
        {
            InitializeComponent();

            AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
            {
                var exception = e.ExceptionObject as Exception;

                Log.Fatal(
                    exception,
                    "Необроблений виняток у AppDomain. Завершення програми: {IsTerminating}",
                    e.IsTerminating);
            };

            TaskScheduler.UnobservedTaskException += (sender, e) =>
            {
                Log.Error(
                    e.Exception,
                    "Необроблений виняток у фоновому Task.");

                e.SetObserved();
            };

            string savedTheme = Preferences.Get("AppTheme", "Світла");

            UserAppTheme = savedTheme == "Темна"
                ? AppTheme.Dark
                : AppTheme.Light;

            _appStateService = appStateService;

            MainPage = _loginPage = loginPage;
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            Window window = base.CreateWindow(activationState);

            window.Stopped += (sender, args) =>
            {
                _appStateService.CurrentState = "Фоновий режим";
                Debug.WriteLine("Стан сесії: " + _appStateService.CurrentState);
            };

            window.Resumed += (sender, args) =>
            {
                _appStateService.CurrentState = "Активний";
                _appStateService.LastResumedAt = DateTime.Now;

                Debug.WriteLine("Стан сесії: " + _appStateService.CurrentState);
                Debug.WriteLine("Останнє відновлення: " + _appStateService.LastResumedAt);
            };

            window.Destroying += (sender, args) =>
            {
                _appStateService.CurrentState = "Завершення";
                Debug.WriteLine("Стан сесії: " + _appStateService.CurrentState);
            };

            return window;
        }
    }
}