namespace laba1_Lavreniuk_FIT2_4.Services;

public interface IPermissionService
{
    Task<bool> EnsureAsync<TPermission>()
        where TPermission : Permissions.BasePermission, new();
}