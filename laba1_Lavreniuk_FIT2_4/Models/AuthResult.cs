using laba1_Lavreniuk_FIT2_4.Models;

namespace laba1_Lavreniuk_FIT2_4.Models;

public class AuthResult
{
    public bool IsSuccess { get; set; }

    public string? Token { get; set; }

    public UserRole? Role { get; set; }

    public string? ErrorMessage { get; set; }
}