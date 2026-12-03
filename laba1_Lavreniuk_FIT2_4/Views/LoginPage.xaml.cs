
using laba1_Lavreniuk_FIT2_4.Services;
using laba1_Lavreniuk_FIT2_4.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Storage;
using Plugin.Maui.Biometric;

namespace laba1_Lavreniuk_FIT2_4.Views;

public partial class LoginPage : ContentPage
{
    private readonly CertificatePinningService _certificatePinningService;
    private readonly IAuthService _authService;
    private readonly ISessionService _sessionService;
    private readonly IBiometric _biometric;

    public LoginPage(
        IAuthService authService,
        ISessionService sessionService,
        IBiometric biometric,
        CertificatePinningService certificatePinningService)

    {
        InitializeComponent();

        _authService = authService;
        _sessionService = sessionService;
        _biometric = biometric;
        _certificatePinningService = certificatePinningService;
    }

    private async void OnLoginClicked(object sender, EventArgs e)
    {
        string login = LoginEntry.Text?.Trim() ?? string.Empty;
        string password = PasswordEntry.Text ?? string.Empty;

        if (string.IsNullOrWhiteSpace(login) ||
            string.IsNullOrWhiteSpace(password))
        {
            ErrorLabel.Text = "Заповніть логін і пароль.";
            ErrorLabel.IsVisible = true;
            return;
        }

        try
        {
            var result = await _authService.LoginAsync(login, password);

            if (!result.IsSuccess)
            {
                ErrorLabel.Text = result.ErrorMessage;
                ErrorLabel.IsVisible = true;
                return;
            }

            if (result.Role.HasValue)
                _sessionService.SetRole(result.Role.Value);

            await DisplayAlert(
                "Успішний вхід",
                $"Ви увійшли як {result.Role}.",
                "OK");

            await OpenAppAsync();
        }
        catch (Exception ex)
        {
            ErrorLabel.Text = $"Помилка авторизації: {ex.Message}";
            ErrorLabel.IsVisible = true;
        }
    }

    private async void OnBiometricLoginClicked(object sender, EventArgs e)
    {
        try
        {
            string? token =
                await SecureStorage.Default.GetAsync("auth_token");

            string? roleText =
                await SecureStorage.Default.GetAsync("auth_role");

            if (string.IsNullOrEmpty(token) ||
                string.IsNullOrEmpty(roleText))
            {
                ErrorLabel.Text =
                    "Спочатку увійдіть за логіном і паролем.";
                ErrorLabel.IsVisible = true;
                return;
            }

            var hardwareStatus =
                await _biometric.GetAuthenticationStatusAsync();

            if (hardwareStatus != BiometricHwStatus.Success)
            {
                ErrorLabel.Text =
                    "Біометрія недоступна або не налаштована на пристрої.";
                ErrorLabel.IsVisible = true;
                return;
            }

            var request = new AuthenticationRequest
            {
                Title = "Підтвердження особи",
                Subtitle = "Підтвердіть вхід за допомогою біометрії",
                Description = "Використайте відбиток пальця",
                NegativeText = "Скасувати",
                AllowPasswordAuth = false,
                AuthStrength = AuthenticatorStrength.Strong
            };

            var response =
                await _biometric.AuthenticateAsync(
                    request,
                    CancellationToken.None);

            if (response.Status != BiometricResponseStatus.Success)
            {
                ErrorLabel.Text = "Біометричну перевірку не пройдено.";
                ErrorLabel.IsVisible = true;
                return;
            }

            if (!Enum.TryParse<UserRole>(roleText, out var role))
            {
                ErrorLabel.Text = "Не вдалося визначити роль користувача.";
                ErrorLabel.IsVisible = true;
                return;
            }

            _sessionService.SetRole(role);

            await DisplayAlert(
                "Успішний вхід",
                "Біометричну перевірку пройдено!",
                "OK");

            await OpenAppAsync();
        }
        catch (Exception ex)
        {
            ErrorLabel.Text =
                $"Помилка біометрії: {ex.Message}";
            ErrorLabel.IsVisible = true;
        }
    }

    private async Task OpenAppAsync()
    {
        var shell = Application.Current!
            .Handler!.MauiContext!.Services
            .GetRequiredService<AppShell>();

        Application.Current.MainPage = shell;

        await Task.CompletedTask;
    }

    private async void OnCertificateTestClicked(object sender, EventArgs e)
    {
        try
        {
            ErrorLabel.Text = "Перевірка сертифіката...";
            ErrorLabel.TextColor = Colors.Gray;
            ErrorLabel.IsVisible = true;

            bool isValid =
                await _certificatePinningService.TestConnectionAsync();

            if (isValid)
            {
                await DisplayAlert(
                    "Успіх",
                    "Сертифікат сервера успішно перевірено!",
                    "OK");
            }
            else
            {
                await DisplayAlert(
                    "Помилка",
                    "Перевірка сертифіката не пройдена або сервер недоступний.",
                    "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Помилка",
                ex.Message,
                "OK");
        }
    }

}
