using laba1_Lavreniuk_FIT2_4.Models;

namespace laba1_Lavreniuk_FIT2_4.Services;

public interface ISessionService
{
    UserRole? CurrentRole { get; }

    bool IsInRole(UserRole role);

    void SetRole(UserRole role);

    void Clear();
}