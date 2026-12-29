namespace SmartKeychain.Mobile.Channels;

using SmartKeychain.Core.Channels;

// Pembungkus Polymorphism agar KeychainController bisa berganti antara BLE dan Mock tanpa diubah.
public sealed class SwitchableCommunicationChannel : BaseCommunicationChannel
{
    private BaseCommunicationChannel _activeChannel;

    public SwitchableCommunicationChannel(BaseCommunicationChannel initialChannel)
    {
        _activeChannel = initialChannel ?? throw new ArgumentNullException(nameof(initialChannel));
        _activeChannel.DataReceived += ForwardDataReceived;
    }

    public BaseCommunicationChannel ActiveChannel => _activeChannel;

    public new bool IsConnected => _activeChannel.IsConnected;

    public new string ActiveEndpoint => _activeChannel.ActiveEndpoint;

    public async Task SwitchToAsync(BaseCommunicationChannel nextChannel)
    {
        ArgumentNullException.ThrowIfNull(nextChannel);
        if (ReferenceEquals(_activeChannel, nextChannel))
        {
            return;
        }

        if (_activeChannel.IsConnected)
        {
            await _activeChannel.DisconnectAsync().ConfigureAwait(false);
        }

        _activeChannel.DataReceived -= ForwardDataReceived;
        _activeChannel = nextChannel;
        _activeChannel.DataReceived += ForwardDataReceived;
        base.IsConnected = _activeChannel.IsConnected;
        base.ActiveEndpoint = _activeChannel.ActiveEndpoint;
    }

    public override async Task ConnectAsync(string endpoint)
    {
        await _activeChannel.ConnectAsync(endpoint).ConfigureAwait(false);
        base.IsConnected = _activeChannel.IsConnected;
        base.ActiveEndpoint = _activeChannel.ActiveEndpoint;
    }

    public override async Task DisconnectAsync()
    {
        await _activeChannel.DisconnectAsync().ConfigureAwait(false);
        base.IsConnected = _activeChannel.IsConnected;
        base.ActiveEndpoint = _activeChannel.ActiveEndpoint;
    }

    public override Task SendRawDataAsync(string data)
    {
        return _activeChannel.SendRawDataAsync(data);
    }

    public override void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _activeChannel.DataReceived -= ForwardDataReceived;
        base.Dispose();
    }

    private void ForwardDataReceived(object? sender, string message)
    {
        OnDataReceived(message);
    }
}
