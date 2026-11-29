using laba1_Lavreniuk_FIT2_4.Models;

namespace laba1_Lavreniuk_FIT2_4.Models;

public class AppUser
{
    public string Login { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public UserRole Role { get; set; }
}