namespace SmartKeychain.Mobile.Services;

using SmartKeychain.Core.Models;
using SmartKeychain.Core.Services;
using SmartKeychain.Mobile.Channels;
using SmartKeychain.Mobile.Models;

// Jembatan state UI mobile <-> KeychainController <-> BLE / Mock channel.
public sealed class MobileDeviceService : IDisposable
{
    private readonly MobileDashboardState _state;
    private readonly BleCommunicationChannel _bleChannel;
    private readonly MobileMockCommunicationChannel _mockChannel;
    private readonly SwitchableCommunicationChannel _switchChannel;
    private readonly KeychainController _controller;
    private readonly SemaphoreSlim _opLock = new(1, 1);
    private readonly CancellationTokenSource _timerCts = new();
    private readonly Task _randomLoopTask;

    private IReadOnlyList<BleDeviceInfo> _scannedDevices = Array.Empty<BleDeviceInfo>();
    private ConnectionKind _connectionKind = ConnectionKind.None;
    private string _connectedLabel = string.Empty;
    private string? _errorMessage;
    private string? _lastTouchNotice;
    private bool _isScanning;
    private bool _isBusy;
    private bool _isDisposed;

    private byte[]? _sourceImageBytes;
    private string _customImageName = string.Empty;
    private OledDitherMode _ditherMode = OledDitherMode.FloydSteinberg;
    private bool _invertImage;
    private bool _cropToFill = true;
    private int _imageThreshold = 128;
    private int _imageRevision;

    public event Action? StateChanged;

    public MobileDeviceService(
        MobileDashboardState state,
        BleCommunicationChannel bleChannel,
        MobileMockCommunicationChannel mockChannel,
        SwitchableCommunicationChannel switchChannel,
        KeychainController controller)
    {
        _state = state ?? throw new ArgumentNullException(nameof(state));
        _bleChannel = bleChannel ?? throw new ArgumentNullException(nameof(bleChannel));
        _mockChannel = mockChannel ?? throw new ArgumentNullException(nameof(mockChannel));
        _switchChannel = switchChannel ?? throw new ArgumentNullException(nameof(switchChannel));
        _controller = controller ?? throw new ArgumentNullException(nameof(controller));

        _controller.ButtonClicked += OnButtonClicked;
        _controller.ButtonHeld += OnButtonHeld;
        _controller.TouchGestureReceived += OnTouchGestureReceived;
        _controller.IdleSleepyReceived += OnIdleSleepyReceived;
        _controller.BatteryChanged += OnBatteryChanged;
        _controller.DeviceReady += OnDeviceReady;
        _bleChannel.ConnectionLost += OnBleConnectionLost;

        _randomLoopTask = Task.Run(() => RunRandomLoopAsync(_timerCts.Token));
    }

    public DashboardSnapshot Snapshot => _state.GetSnapshot();
    public IReadOnlyList<BleDeviceInfo> ScannedDevices => _scannedDevices;
    public ConnectionKind ConnectionKind => _connectionKind;
    public bool IsConnected => _switchChannel.IsConnected && _connectionKind != ConnectionKind.None;
    public string ConnectedLabel => IsConnected ? _connectedLabel : string.Empty;
    public string? ErrorMessage => _errorMessage;
    public string? LastTouchNotice => _lastTouchNotice;
    public bool IsScanning => _isScanning;
    public bool IsBusy => _isBusy;
    public string LastMockPayload => _mockChannel.LastSentPayload;

    public bool HasSourceImage => _sourceImageBytes is not null;
    public string CustomImageName => _customImageName;
    public OledDitherMode DitherMode => _ditherMode;
    public bool InvertImage => _invertImage;
    public bool CropToFill => _cropToFill;
    public int ImageThreshold => _imageThreshold;
    public int ImageRevision => _imageRevision;
    public byte[]? GetCustomImageBitmap() => _state.GetCustomImageBitmap();

    public async Task ScanBleAsync()
    {
        _errorMessage = null;
        _isScanning = true;
        NotifyChanged();

        try
        {
            bool granted = await BlePermissions.EnsureGrantedAsync().ConfigureAwait(false);
            if (!granted)
            {
                _errorMessage = "Izin Bluetooth belum diberikan. Aktifkan izin perangkat sekitar untuk scan ESP32.";
                return;
            }

            _scannedDevices = await _bleChannel.ScanAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
            if (_scannedDevices.Count == 0)
            {
                _errorMessage = "Belum ada perangkat BLE ditemukan. Pastikan ESP32 menyala dengan firmware BLE dan Bluetooth HP aktif.";
            }
        }
        catch (Exception ex)
        {
            _errorMessage = ex.Message;
        }
        finally
        {
            _isScanning = false;
            NotifyChanged();
        }
    }

    public async Task ConnectBleAsync(BleDeviceInfo device)
    {
        ArgumentNullException.ThrowIfNull(device);
        _errorMessage = null;
        _isBusy = true;
        NotifyChanged();

        await _opLock.WaitAsync().ConfigureAwait(false);
        try
        {
            bool granted = await BlePermissions.EnsureGrantedAsync().ConfigureAwait(false);
            if (!granted)
            {
                _errorMessage = "Izin Bluetooth diperlukan untuk menyambung ke ESP32.";
                return;
            }

            await _switchChannel.SwitchToAsync(_bleChannel).ConfigureAwait(false);
            await _controller.ConnectAsync(device.Id.ToString()).ConfigureAwait(false);

            _connectionKind = ConnectionKind.Ble;
            _connectedLabel = device.Name;
            await ApplySnapshotCoreAsync(_state.GetSnapshot(), force: true).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _connectionKind = ConnectionKind.None;
            _connectedLabel = string.Empty;
            _errorMessage = $"Gagal menyambung ke {device.Name}: {ex.Message}";
            await DisconnectQuietlyAsync().ConfigureAwait(false);
        }
        finally
        {
            _isBusy = false;
            ReleaseOpLockSafely();
            NotifyChanged();
        }
    }

    public async Task ConnectMockAsync()
    {
        _errorMessage = null;
        _isBusy = true;
        NotifyChanged();

        await _opLock.WaitAsync().ConfigureAwait(false);
        try
        {
            await _switchChannel.SwitchToAsync(_mockChannel).ConfigureAwait(false);
            await _controller.ConnectAsync("VIRTUAL_EMULATOR").ConfigureAwait(false);

            _connectionKind = ConnectionKind.Mock;
            _connectedLabel = "Simulator Virtual";
            await ApplySnapshotCoreAsync(_state.GetSnapshot(), force: true).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _errorMessage = ex.Message;
        }
        finally
        {
            _isBusy = false;
            ReleaseOpLockSafely();
            NotifyChanged();
        }
    }

    public async Task DisconnectAsync()
    {
        _errorMessage = null;
        _isBusy = true;
        NotifyChanged();

        await _opLock.WaitAsync().ConfigureAwait(false);
        try
        {
            await _controller.DisconnectAsync().ConfigureAwait(false);
            _connectionKind = ConnectionKind.None;
            _connectedLabel = string.Empty;
            _state.SetBatteryPercentage(null);
        }
        catch (Exception ex)
        {
            _errorMessage = ex.Message;
        }
        finally
        {
            _isBusy = false;
            ReleaseOpLockSafely();
            NotifyChanged();
        }
    }

    public async Task SetEmotionAsync(RobotEmotion emotion)
    {
        _errorMessage = null;
        _lastTouchNotice = null;
        _state.SetEmotion(emotion);
        NotifyChanged();
        await ApplyToDeviceAsync().ConfigureAwait(false);
    }

    public async Task SetModeAsync(DeviceMode mode)
    {
        _errorMessage = null;
        _state.SetMode(mode);
        NotifyChanged();
        await ApplyToDeviceAsync().ConfigureAwait(false);
    }

    public void SetChangeMode(ExpressionChangeMode changeMode, int intervalSeconds)
    {
        _errorMessage = null;
        _state.SetChangeMode(changeMode, intervalSeconds, DateTimeOffset.UtcNow);
        NotifyChanged();
    }

    public async Task SetTouchEnabledAsync(bool enabled)
    {
        _errorMessage = null;
        _state.SetTouchEnabled(enabled);
        if (!enabled)
        {
            _lastTouchNotice = "Sensor sentuh dimatikan (Mode Setting Manual)";
        }
        else if (_lastTouchNotice?.Contains("dimatikan", StringComparison.OrdinalIgnoreCase) == true)
        {
            _lastTouchNotice = null;
        }

        NotifyChanged();

        if (!IsConnected)
        {
            return;
        }

        await _opLock.WaitAsync().ConfigureAwait(false);
        try
        {
            await _controller.SetTouchEnabledAsync(enabled).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _errorMessage = $"Gagal mengubah mode sensor sentuh: {ex.Message}";
            await DisconnectQuietlyAsync().ConfigureAwait(false);
        }
        finally
        {
            ReleaseOpLockSafely();
            NotifyChanged();
        }
    }

    public async Task SetAnimationPlayingAsync(bool playing)
    {
        _errorMessage = null;
        _state.SetAnimationPlaying(playing);
        NotifyChanged();

        if (!IsConnected)
        {
            return;
        }

        await _opLock.WaitAsync().ConfigureAwait(false);
        try
        {
            await _controller.SetAnimationPlayingAsync(playing).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _errorMessage = $"Gagal mengubah status animasi di ESP32: {ex.Message}";
            await DisconnectQuietlyAsync().ConfigureAwait(false);
        }
        finally
        {
            ReleaseOpLockSafely();
            NotifyChanged();
        }
    }

    public async Task PickGalleryImageAsync()
    {
        _errorMessage = null;
        try
        {
            await BlePermissions.EnsureGalleryGrantedAsync().ConfigureAwait(false);
            List<FileResult> photos = await MainThread.InvokeOnMainThreadAsync(() =>
                MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions
                {
                    Title = "Pilih gambar untuk Mimo",
                    SelectionLimit = 1
                })).ConfigureAwait(false);

            FileResult? photo = photos.FirstOrDefault();
            if (photo is null)
            {
                return;
            }

            byte[] source = await OledImageConverter.LoadSourceBytesAsync(photo).ConfigureAwait(false);
            string label = string.IsNullOrWhiteSpace(photo.FileName) ? "Foto Galeri" : photo.FileName;
            await ApplySourceImageBytesAsync(source, label).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _errorMessage = $"Gagal membuka galeri: {ex.Message}";
            NotifyChanged();
        }
    }

    public async Task CaptureCameraImageAsync()
    {
        _errorMessage = null;
        try
        {
            bool granted = await BlePermissions.EnsureCameraGrantedAsync().ConfigureAwait(false);
            if (!granted)
            {
                _errorMessage = "Izin kamera belum diberikan. Aktifkan izin kamera untuk mengambil foto.";
                NotifyChanged();
                return;
            }

            byte[]? source = null;
#if ANDROID
            MainActivity activity = MainActivity.Current
                ?? (Platform.CurrentActivity as MainActivity)
                ?? throw new InvalidOperationException("Activity Android tidak aktif.");

            source = await MainThread.InvokeOnMainThreadAsync(() => activity.CapturePhotoBytesAsync()).ConfigureAwait(false);
#else
            if (!MediaPicker.Default.IsCaptureSupported)
            {
                _errorMessage = "Kamera tidak didukung di perangkat ini.";
                NotifyChanged();
                return;
            }

            FileResult? photo = await MainThread.InvokeOnMainThreadAsync(() =>
                MediaPicker.Default.CapturePhotoAsync(new MediaPickerOptions { Title = "Jepret foto untuk Mimo" })).ConfigureAwait(false);

            if (photo is not null)
            {
                source = await OledImageConverter.LoadSourceBytesAsync(photo).ConfigureAwait(false);
            }
#endif

            if (source is null || source.Length == 0)
            {
                return;
            }

            await ApplySourceImageBytesAsync(source, "Jepretan Kamera").ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _errorMessage = $"Gagal mengambil foto kamera: {ex.Message}";
            NotifyChanged();
        }
    }

    public async Task UpdateImageOptionsAsync(OledDitherMode ditherMode, bool invert, bool cropToFill, int threshold, bool sendImmediately = true)
    {
        _ditherMode = ditherMode;
        _invertImage = invert;
        _cropToFill = cropToFill;
        _imageThreshold = Math.Clamp(threshold, 40, 215);

        if (_sourceImageBytes is null)
        {
            NotifyChanged();
            return;
        }

        byte[] bitmap = OledImageConverter.ConvertToOledBitmap(
            _sourceImageBytes,
            _ditherMode,
            _imageThreshold,
            _invertImage,
            _cropToFill);

        _state.SetCustomImageBitmap(bitmap, switchToImageMode: true);
        _imageRevision++;
        NotifyChanged();

        if (sendImmediately && IsConnected)
        {
            await SendCurrentImageToDeviceAsync().ConfigureAwait(false);
        }
    }

    public async Task SendCurrentImageToDeviceAsync()
    {
        byte[]? bitmap = _state.GetCustomImageBitmap();
        if (bitmap is null)
        {
            _errorMessage = "Pilih gambar dari galeri atau jepret kamera dulu.";
            NotifyChanged();
            return;
        }

        _errorMessage = null;
        _state.SetMode(DeviceMode.Image);
        NotifyChanged();

        if (!IsConnected)
        {
            return;
        }

        _isBusy = true;
        NotifyChanged();

        await _opLock.WaitAsync().ConfigureAwait(false);
        try
        {
            await _controller.SendImageAsync(bitmap).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _errorMessage = $"Gagal mengirim gambar ke ESP32: {ex.Message}";
            await DisconnectQuietlyAsync().ConfigureAwait(false);
        }
        finally
        {
            _isBusy = false;
            ReleaseOpLockSafely();
            NotifyChanged();
        }
    }

    public void TriggerMockButtonClick()
    {
        if (_connectionKind == ConnectionKind.Mock) _mockChannel.TriggerVirtualButtonClick();
    }

    public void TriggerMockButtonHold()
    {
        if (_connectionKind == ConnectionKind.Mock) _mockChannel.TriggerVirtualButtonHold();
    }

    public void TriggerMockTouchPet()
    {
        if (_connectionKind != ConnectionKind.Mock) return;
        if (!_state.GetSnapshot().TouchEnabled)
        {
            _lastTouchNotice = "Sensor sentuh sedang dimatikan (Mode Manual)";
            NotifyChanged();
            return;
        }
        _mockChannel.TriggerVirtualTouchPet();
    }

    public void TriggerMockTouchSingleTap()
    {
        if (_connectionKind != ConnectionKind.Mock) return;
        if (!_state.GetSnapshot().TouchEnabled)
        {
            _lastTouchNotice = "Sensor sentuh sedang dimatikan (Mode Manual)";
            NotifyChanged();
            return;
        }
        _mockChannel.TriggerVirtualTouchSingleTap();
    }

    public void TriggerMockTouchMultiTap()
    {
        if (_connectionKind != ConnectionKind.Mock) return;
        if (!_state.GetSnapshot().TouchEnabled)
        {
            _lastTouchNotice = "Sensor sentuh sedang dimatikan (Mode Manual)";
            NotifyChanged();
            return;
        }
        _mockChannel.TriggerVirtualTouchMultiTap();
    }

    public void TriggerMockTouchRapidTap()
    {
        if (_connectionKind != ConnectionKind.Mock) return;
        if (!_state.GetSnapshot().TouchEnabled)
        {
            _lastTouchNotice = "Sensor sentuh sedang dimatikan (Mode Manual)";
            NotifyChanged();
            return;
        }
        _mockChannel.TriggerVirtualTouchRapidTap();
    }

    public void SetMockBattery(int percent)
    {
        if (_connectionKind == ConnectionKind.Mock)
        {
            _mockChannel.TriggerVirtualBattery(percent);
        }
    }

    public void ClearError()
    {
        _errorMessage = null;
        NotifyChanged();
    }

    private async Task ApplySourceImageBytesAsync(byte[] source, string label)
    {
        _isBusy = true;
        NotifyChanged();

        try
        {
            byte[] bitmap = OledImageConverter.ConvertToOledBitmap(
                source,
                _ditherMode,
                _imageThreshold,
                _invertImage,
                _cropToFill);

            _sourceImageBytes = source;
            _customImageName = label;
            _state.SetCustomImageBitmap(bitmap, switchToImageMode: true);
            _imageRevision++;
        }
        finally
        {
            _isBusy = false;
            NotifyChanged();
        }

        if (IsConnected)
        {
            await SendCurrentImageToDeviceAsync().ConfigureAwait(false);
        }
    }

    private async Task ApplyToDeviceAsync(bool force = false)
    {
        if (!IsConnected)
        {
            return;
        }

        await _opLock.WaitAsync().ConfigureAwait(false);
        try
        {
            await ApplySnapshotCoreAsync(_state.GetSnapshot(), force).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _errorMessage = $"Gagal mengirim perintah: {ex.Message}";
            await DisconnectQuietlyAsync().ConfigureAwait(false);
        }
        finally
        {
            ReleaseOpLockSafely();
            NotifyChanged();
        }
    }

    private async Task ApplySnapshotCoreAsync(DashboardSnapshot snapshot, bool force)
    {
        if (!IsConnected)
        {
            return;
        }

        if (force)
        {
            await _controller.SyncTimeAsync().ConfigureAwait(false);
            await _controller.SetTouchEnabledAsync(snapshot.TouchEnabled).ConfigureAwait(false);
            await _controller.SetAnimationPlayingAsync(snapshot.IsAnimationPlaying).ConfigureAwait(false);
        }
        else
        {
            if (_controller.IsTouchEnabled != snapshot.TouchEnabled)
            {
                await _controller.SetTouchEnabledAsync(snapshot.TouchEnabled).ConfigureAwait(false);
            }
            if (_controller.IsAnimationPlaying != snapshot.IsAnimationPlaying)
            {
                await _controller.SetAnimationPlayingAsync(snapshot.IsAnimationPlaying).ConfigureAwait(false);
            }
        }

        if (snapshot.Mode == DeviceMode.Face)
        {
            if (force
                || _controller.CurrentMode != DeviceMode.Face
                || _controller.CurrentEmotion != snapshot.Emotion)
            {
                await _controller.SetEmotionAsync(snapshot.Emotion).ConfigureAwait(false);
            }
        }
        else if (snapshot.Mode == DeviceMode.Clock)
        {
            if (force)
            {
                await _controller.SetEmotionAsync(snapshot.Emotion).ConfigureAwait(false);
            }

            if (force || _controller.CurrentMode != DeviceMode.Clock)
            {
                await _controller.SyncTimeAsync().ConfigureAwait(false);
                await _controller.SetModeAsync(DeviceMode.Clock).ConfigureAwait(false);
            }
        }
        else if (snapshot.Mode == DeviceMode.Image)
        {
            byte[]? bitmap = _state.GetCustomImageBitmap();
            if (bitmap is not null)
            {
                await _controller.SendImageAsync(bitmap).ConfigureAwait(false);
            }
            else if (force || _controller.CurrentMode != DeviceMode.Image)
            {
                await _controller.SetModeAsync(DeviceMode.Image).ConfigureAwait(false);
            }
        }
    }

    private async Task RunRandomLoopAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        try
        {
            while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
            {
                DateTimeOffset now = DateTimeOffset.UtcNow;
                if (_state.TryApplyRandomExpression(now, Random.Shared))
                {
                    NotifyChanged();
                    await ApplyToDeviceAsync().ConfigureAwait(false);
                }
                else if ((!IsConnected || _connectionKind == ConnectionKind.Mock)
                         && _state.TryApplyIdleSleepy(now))
                {
                    _lastTouchNotice = "Mimo diam >15 detik → Mengantuk";
                    NotifyChanged();
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private async Task DisconnectQuietlyAsync()
    {
        try
        {
            await _controller.DisconnectAsync().ConfigureAwait(false);
        }
        catch
        {
        }

        _connectionKind = ConnectionKind.None;
        _connectedLabel = string.Empty;
        _state.SetBatteryPercentage(null);
    }

    private void OnButtonClicked(object? sender, EventArgs e)
    {
        _state.SetMode(_controller.CurrentMode);
        NotifyChanged();
    }

    private void OnButtonHeld(object? sender, EventArgs e)
    {
        var emotions = DisplayOptions.Emotions;
        var current = _state.GetSnapshot().Emotion;
        int idx = 0;
        for (int i = 0; i < emotions.Count; i++)
        {
            if (emotions[i].Value == current)
            {
                idx = (i + 1) % emotions.Count;
                break;
            }
        }

        _ = SetEmotionAsync(emotions[idx].Value);
    }

    private void OnTouchGestureReceived(object? sender, DeviceEvent gesture)
    {
        if (!_state.GetSnapshot().TouchEnabled)
        {
            return;
        }

        _state.SetEmotion(_controller.CurrentEmotion);
        _lastTouchNotice = gesture switch
        {
            DeviceEvent.TouchPet => "Mimo dielus → Senang",
            DeviceEvent.TouchSingleTap => "Diketuk 1x → Kedip sebelah",
            DeviceEvent.TouchMultiTap => "Diketuk 2x → Pusing",
            DeviceEvent.TouchRapidTap => "Diketuk 3x+ → Marah!",
            _ => null
        };
        NotifyChanged();
    }

    private void OnIdleSleepyReceived(object? sender, EventArgs e)
    {
        if (_state.TrySetIdleSleepyFromDevice())
        {
            _lastTouchNotice = "Mimo diam >15 detik → Mengantuk";
            NotifyChanged();
        }
    }

    private void OnBatteryChanged(object? sender, int? percent)
    {
        _state.SetBatteryPercentage(percent);
        NotifyChanged();
    }

    private void OnDeviceReady(object? sender, EventArgs e)
    {
        NotifyChanged();
    }

    private void OnBleConnectionLost(object? sender, string reason)
    {
        _connectionKind = ConnectionKind.None;
        _connectedLabel = string.Empty;
        _state.SetBatteryPercentage(null);
        _errorMessage = reason;
        NotifyChanged();
    }

    private void NotifyChanged()
    {
        StateChanged?.Invoke();
    }

    private void ReleaseOpLockSafely()
    {
        try
        {
            _opLock.Release();
        }
        catch (ObjectDisposedException)
        {
        }
    }

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        _timerCts.Cancel();
        _controller.ButtonClicked -= OnButtonClicked;
        _controller.ButtonHeld -= OnButtonHeld;
        _controller.TouchGestureReceived -= OnTouchGestureReceived;
        _controller.IdleSleepyReceived -= OnIdleSleepyReceived;
        _controller.BatteryChanged -= OnBatteryChanged;
        _controller.DeviceReady -= OnDeviceReady;
        _bleChannel.ConnectionLost -= OnBleConnectionLost;
        _timerCts.Dispose();
        _opLock.Dispose();
    }
}
