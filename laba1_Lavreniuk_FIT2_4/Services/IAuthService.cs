using laba1_Lavreniuk_FIT2_4.Models;

namespace laba1_Lavreniuk_FIT2_4.Services;

public interface IAuthService
{
    Task<AuthResult> LoginAsync(string login, string password);

    Task LogoutAsync();
}