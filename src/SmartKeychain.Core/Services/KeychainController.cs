namespace SmartKeychain.Core.Services;

using SmartKeychain.Core.Interfaces;
using SmartKeychain.Core.Models;

/// <summary>
/// Implementasi <see cref="IKeychainController"/> yang memformat perintah lewat <see cref="ProtocolFormatter"/>
/// dan mengirimkannya ke perangkat melalui <see cref="ICommunicationChannel"/>.
/// </summary>
public class KeychainController : IKeychainController, IDisposable
{
    private readonly ICommunicationChannel _channel;
    private readonly SemaphoreSlim _sendLock = new SemaphoreSlim(1, 1);
    private bool _isDisposed;

    public DeviceMode CurrentMode { get; private set; } = DeviceMode.Face;
    public RobotEmotion CurrentEmotion { get; private set; } = RobotEmotion.Normal;
    public bool IsConnected => _channel.IsConnected;

    public event EventHandler<DeviceMode>? ModeChanged;
    public event EventHandler<RobotEmotion>? EmotionChanged;
    public event EventHandler? ButtonClicked;
    public event EventHandler? ButtonHeld;
    public event EventHandler? DeviceReady;

    public KeychainController(ICommunicationChannel channel)
    {
        _channel = channel ?? throw new ArgumentNullException(nameof(channel));
        _channel.DataReceived += OnChannelDataReceived;
    }

    public Task ConnectAsync(string endpoint)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        return _channel.ConnectAsync(endpoint);
    }

    public Task DisconnectAsync()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        return _channel.DisconnectAsync();
    }

    public async Task SendMediaUpdateAsync(MediaTrackInfo track)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        ArgumentNullException.ThrowIfNull(track);

        string payload = ProtocolFormatter.FormatMedia(track);
        await SendPayloadLockedAsync(payload).ConfigureAwait(false);
    }

    public async Task SetEmotionAsync(RobotEmotion emotion)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        string payload = ProtocolFormatter.FormatEmotion(emotion);
        bool emotionChanged;
        bool modeChanged;

        await _sendLock.WaitAsync().ConfigureAwait(false);
        try
        {
            await _channel.SendRawDataAsync(payload).ConfigureAwait(false);
            emotionChanged = CurrentEmotion != emotion;
            modeChanged = CurrentMode != DeviceMode.Face;
            CurrentEmotion = emotion;
            CurrentMode = DeviceMode.Face;
        }
        finally
        {
            ReleaseSendLockSafely();
        }

        if (emotionChanged)
        {
            EmotionChanged?.Invoke(this, emotion);
        }

        if (modeChanged)
        {
            ModeChanged?.Invoke(this, DeviceMode.Face);
        }
    }

    public async Task SetModeAsync(DeviceMode mode)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        string payload = ProtocolFormatter.FormatMode(mode);
        bool modeChanged;

        await _sendLock.WaitAsync().ConfigureAwait(false);
        try
        {
            await _channel.SendRawDataAsync(payload).ConfigureAwait(false);
            modeChanged = CurrentMode != mode;
            CurrentMode = mode;
        }
        finally
        {
            ReleaseSendLockSafely();
        }

        if (modeChanged)
        {
            ModeChanged?.Invoke(this, mode);
        }
    }

    public async Task SyncTimeAsync(DateTime? localTime = null)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        string payload = ProtocolFormatter.FormatTime(localTime ?? DateTime.Now);
        await SendPayloadLockedAsync(payload).ConfigureAwait(false);
    }

    public async Task SyncStateAsync()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        await _sendLock.WaitAsync().ConfigureAwait(false);
        try
        {
            string emotionPayload = ProtocolFormatter.FormatEmotion(CurrentEmotion);
            await _channel.SendRawDataAsync(emotionPayload).ConfigureAwait(false);

            string modePayload = ProtocolFormatter.FormatMode(CurrentMode);
            await _channel.SendRawDataAsync(modePayload).ConfigureAwait(false);

            string timePayload = ProtocolFormatter.FormatTime(DateTime.Now);
            await _channel.SendRawDataAsync(timePayload).ConfigureAwait(false);
        }
        finally
        {
            ReleaseSendLockSafely();
        }
    }

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        _channel.DataReceived -= OnChannelDataReceived;
        _sendLock.Dispose();
    }

    private async Task SendPayloadLockedAsync(string payload)
    {
        await _sendLock.WaitAsync().ConfigureAwait(false);
        try
        {
            await _channel.SendRawDataAsync(payload).ConfigureAwait(false);
        }
        finally
        {
            ReleaseSendLockSafely();
        }
    }

    private void OnChannelDataReceived(object? sender, string message)
    {
        if (_isDisposed || !ProtocolFormatter.TryParseEvent(message, out DeviceEvent deviceEvent))
        {
            return;
        }

        switch (deviceEvent)
        {
            case DeviceEvent.ButtonClick:
                _ = HandleButtonClickSafeAsync();
                break;
            case DeviceEvent.ButtonHold:
                ButtonHeld?.Invoke(this, EventArgs.Empty);
                break;
            case DeviceEvent.DeviceReady:
                DeviceReady?.Invoke(this, EventArgs.Empty);
                _ = SyncOnReadySafeAsync();
                break;
        }
    }

    private async Task HandleButtonClickSafeAsync()
    {
        DeviceMode nextMode;
        try
        {
            await _sendLock.WaitAsync().ConfigureAwait(false);
            try
            {
                if (_isDisposed)
                {
                    return;
                }

                nextMode = CurrentMode == DeviceMode.Face ? DeviceMode.Clock : DeviceMode.Face;
                CurrentMode = nextMode;

                if (_channel.IsConnected)
                {
                    string modePayload = ProtocolFormatter.FormatMode(nextMode);
                    await _channel.SendRawDataAsync(modePayload).ConfigureAwait(false);
                }
            }
            finally
            {
                ReleaseSendLockSafely();
            }
        }
        catch (Exception)
        {
            // Hindari unhandled exception pada thread penerima serial saat port terputus
            return;
        }

        ButtonClicked?.Invoke(this, EventArgs.Empty);
        ModeChanged?.Invoke(this, nextMode);
    }

    private async Task SyncOnReadySafeAsync()
    {
        try
        {
            if (_isDisposed || !_channel.IsConnected)
            {
                return;
            }

            await SyncStateAsync().ConfigureAwait(false);
        }
        catch (Exception)
        {
            // Hindari unhandled exception pada thread penerima serial saat port terputus
        }
    }

    private void ReleaseSendLockSafely()
    {
        try
        {
            _sendLock.Release();
        }
        catch (ObjectDisposedException)
        {
        }
    }
}
