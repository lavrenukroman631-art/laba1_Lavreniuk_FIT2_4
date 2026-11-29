using laba1_Lavreniuk_FIT2_4.Models;
using Microsoft.Maui.Storage;

namespace laba1_Lavreniuk_FIT2_4.Services;

public class AuthService : IAuthService
{
    private readonly List<AppUser> _users = new()
    {
        new AppUser
        {
            Login = "admin",
            Password = "admin123",
            Role = UserRole.Administrator
        },
        new AppUser
        {
            Login = "student",
            Password = "student123",
            Role = UserRole.Student
        }
    };

    public async Task<AuthResult> LoginAsync(string login, string password)
    {
        var user = _users.FirstOrDefault(u =>
            u.Login == login && u.Password == password);

        if (user == null)
        {
            return new AuthResult
            {
                IsSuccess = false,
                ErrorMessage = "Неправильний логін або пароль."
            };
        }

        // це демонстраційний токен для лабораторної роботи
        // у реальному застосунку його буде видавати сервер після авторизації
        string token = Guid.NewGuid().ToString();

        await SecureStorage.Default.SetAsync("auth_token", token);
        await SecureStorage.Default.SetAsync("auth_role", user.Role.ToString());

        return new AuthResult
        {
            IsSuccess = true,
            Token = token,
            Role = user.Role
        };
    }

    public async Task LogoutAsync()
    {
        SecureStorage.Default.Remove("auth_token");
        SecureStorage.Default.Remove("auth_role");
        await Task.CompletedTask;
    }
}