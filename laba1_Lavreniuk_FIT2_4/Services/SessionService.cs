using laba1_Lavreniuk_FIT2_4.Models;

namespace laba1_Lavreniuk_FIT2_4.Services;

public class SessionService : ISessionService
{
    public UserRole? CurrentRole { get; private set; }

    public bool IsInRole(UserRole role)
    {
        return CurrentRole == role;
    }

    public void SetRole(UserRole role)
    {
        CurrentRole = role;
    }

    public void Clear()
    {
        CurrentRole = null;
    }
}