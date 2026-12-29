namespace SmartKeychain.Mobile.Services;

public static class BlePermissions
{
    public static async Task<bool> EnsureGrantedAsync()
    {
#if ANDROID
        return await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(31))
            {
                PermissionStatus status = await Permissions.CheckStatusAsync<AndroidBlePermissions>();
                if (status != PermissionStatus.Granted)
                {
                    status = await Permissions.RequestAsync<AndroidBlePermissions>();
                }
                return status == PermissionStatus.Granted;
            }

            PermissionStatus locationStatus = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (locationStatus != PermissionStatus.Granted)
            {
                locationStatus = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            }
            return locationStatus == PermissionStatus.Granted;
        });
#else
        await Task.CompletedTask;
        return true;
#endif
    }

    public static async Task<bool> EnsureCameraGrantedAsync()
    {
        return await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            PermissionStatus status = await Permissions.CheckStatusAsync<Permissions.Camera>();
            if (status != PermissionStatus.Granted)
            {
                status = await Permissions.RequestAsync<Permissions.Camera>();
            }
            return status == PermissionStatus.Granted;
        });
    }

    public static async Task<bool> EnsureGalleryGrantedAsync()
    {
#if ANDROID
        return await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(33))
            {
                // Android 13+ Photo Picker juga bisa jalan tanpa izin, namun izin READ_MEDIA_IMAGES memastikan kompatibilitas OEM
                PermissionStatus status = await Permissions.CheckStatusAsync<Permissions.Photos>();
                if (status != PermissionStatus.Granted)
                {
                    await Permissions.RequestAsync<Permissions.Photos>();
                }
                return true;
            }

            PermissionStatus readStatus = await Permissions.CheckStatusAsync<Permissions.StorageRead>();
            if (readStatus != PermissionStatus.Granted)
            {
                readStatus = await Permissions.RequestAsync<Permissions.StorageRead>();
            }
            return readStatus == PermissionStatus.Granted;
        });
#else
        await Task.CompletedTask;
        return true;
#endif
    }

#if ANDROID
    private sealed class AndroidBlePermissions : Permissions.BasePlatformPermission
    {
        public override (string androidPermission, bool isRuntime)[] RequiredPermissions =>
            OperatingSystem.IsAndroidVersionAtLeast(31)
                ? new[]
                {
                    (Android.Manifest.Permission.BluetoothScan, true),
                    (Android.Manifest.Permission.BluetoothConnect, true)
                }
                : Array.Empty<(string, bool)>();
    }
#endif
}
