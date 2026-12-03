namespace laba1_Lavreniuk_FIT2_4.Services;

public class PermissionService : IPermissionService
{
    public async Task<bool> EnsureAsync<TPermission>()
        where TPermission : Permissions.BasePermission, new()
    {
        var status = await Permissions.CheckStatusAsync<TPermission>();

        if (status == PermissionStatus.Granted)
            return true;

        if (Permissions.ShouldShowRationale<TPermission>())
        {
            await Shell.Current.DisplayAlert(
                "Потрібен дозвіл",
                "Дозвіл потрібен для роботи з камерою або геолокацією.",
                "OK");
        }

        status = await Permissions.RequestAsync<TPermission>();

        return status == PermissionStatus.Granted;
    }
}