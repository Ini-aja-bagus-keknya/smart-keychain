using Android.App;
using Android.Content.PM;
using Android.OS;
using AndroidX.Activity.Result;
using AndroidX.Activity.Result.Contract;

namespace SmartKeychain.Mobile;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    private const string PendingPhotoPathKey = "mimo_pending_photo_path";

    private static TaskCompletionSource<byte[]?>? s_pendingPhotoTcs;

    private ActivityResultLauncher? _takePictureLauncher;
    private string? _pendingPhotoPath;

    public static MainActivity? Current { get; private set; }

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        Current = this;
        _takePictureLauncher = RegisterForActivityResult(
            new ActivityResultContracts.TakePicture(),
            new TakePictureCallback(this));

        _pendingPhotoPath = savedInstanceState?.GetString(PendingPhotoPathKey);
        base.OnCreate(savedInstanceState);
    }

    protected override void OnResume()
    {
        base.OnResume();
        Current = this;
    }

    protected override void OnSaveInstanceState(Bundle outState)
    {
        if (!string.IsNullOrEmpty(_pendingPhotoPath))
        {
            outState.PutString(PendingPhotoPathKey, _pendingPhotoPath);
        }

        base.OnSaveInstanceState(outState);
    }

    public Task<byte[]?> CapturePhotoBytesAsync()
    {
        if (_takePictureLauncher is null)
        {
            throw new InvalidOperationException("Kamera belum siap. Tutup lalu buka ulang aplikasi.");
        }

        if (s_pendingPhotoTcs is not null && !s_pendingPhotoTcs.Task.IsCompleted)
        {
            s_pendingPhotoTcs.TrySetCanceled();
        }

        var cacheDir = new Java.IO.File(CacheDir, "camera");
        cacheDir.Mkdirs();
        var photoFile = new Java.IO.File(cacheDir, $"mimo_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}.jpg");

        Android.Net.Uri photoUri = AndroidX.Core.Content.FileProvider.GetUriForFile(
            this,
            $"{PackageName}.fileProvider",
            photoFile) ?? throw new InvalidOperationException("Gagal membuat URI FileProvider kamera.");

        var tcs = new TaskCompletionSource<byte[]?>(TaskCreationOptions.RunContinuationsAsynchronously);
        s_pendingPhotoTcs = tcs;
        _pendingPhotoPath = photoFile.AbsolutePath;

        try
        {
            _takePictureLauncher.Launch(photoUri);
        }
        catch (Android.Content.ActivityNotFoundException)
        {
            s_pendingPhotoTcs = null;
            _pendingPhotoPath = null;
            throw new InvalidOperationException("Aplikasi kamera tidak ditemukan di perangkat ini.");
        }

        return tcs.Task;
    }

    private void CompleteCapture(bool success)
    {
        TaskCompletionSource<byte[]?>? tcs = s_pendingPhotoTcs;
        string? path = _pendingPhotoPath;
        s_pendingPhotoTcs = null;
        _pendingPhotoPath = null;

        if (tcs is null)
        {
            return;
        }

        if (!success || string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            tcs.TrySetResult(null);
            return;
        }

        try
        {
            byte[] bytes = File.ReadAllBytes(path);
            try { File.Delete(path); } catch { }
            tcs.TrySetResult(bytes.Length > 0 ? bytes : null);
        }
        catch (Exception ex)
        {
            tcs.TrySetException(ex);
        }
    }

    private sealed class TakePictureCallback : Java.Lang.Object, IActivityResultCallback
    {
        private readonly MainActivity _activity;

        public TakePictureCallback(MainActivity activity)
        {
            _activity = activity;
        }

        public void OnActivityResult(Java.Lang.Object? result)
        {
            bool ok = result is Java.Lang.Boolean b && b.BooleanValue();
            _activity.CompleteCapture(ok);
        }
    }
}
