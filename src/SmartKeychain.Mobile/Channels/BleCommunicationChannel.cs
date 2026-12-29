namespace SmartKeychain.Mobile.Channels;

using System.Text;
using Plugin.BLE;
using Plugin.BLE.Abstractions;
using Plugin.BLE.Abstractions.Contracts;
using Plugin.BLE.Abstractions.EventArgs;
using SmartKeychain.Core.Channels;
using SmartKeychain.Mobile.Models;

// Channel komunikasi BLE GATT (Nordic UART Service) ke ESP32 Smart Keychain.
public sealed class BleCommunicationChannel : BaseCommunicationChannel
{
    public static readonly Guid UartServiceUuid = Guid.Parse("6E400001-B5A3-F393-E0A9-E50E24DCCA9E");
    public static readonly Guid RxCharacteristicUuid = Guid.Parse("6E400002-B5A3-F393-E0A9-E50E24DCCA9E");
    public static readonly Guid TxCharacteristicUuid = Guid.Parse("6E400003-B5A3-F393-E0A9-E50E24DCCA9E");

    private const int DefaultWriteChunkBytes = 20;
    private const int MaxLineBufferLength = 4096;

    private readonly IBluetoothLE _ble;
    private readonly IAdapter _adapter;
    private readonly SemaphoreSlim _bleLock = new(1, 1);
    private readonly object _rxLock = new();
    private readonly StringBuilder _rxBuffer = new();
    private readonly Dictionary<Guid, IDevice> _discoveredDevices = new();

    private IDevice? _device;
    private ICharacteristic? _rxCharacteristic;
    private ICharacteristic? _txCharacteristic;
    private int _writeChunkBytes = DefaultWriteChunkBytes;

    public event EventHandler<string>? ConnectionLost;

    public string ConnectedDeviceName { get; private set; } = string.Empty;

    public bool IsBluetoothOn => _ble.IsAvailable && _ble.State == BluetoothState.On;

    public BleCommunicationChannel()
    {
        _ble = CrossBluetoothLE.Current;
        _adapter = CrossBluetoothLE.Current.Adapter;
        _adapter.DeviceDisconnected += OnAdapterDeviceDisconnected;
        _adapter.DeviceConnectionLost += OnAdapterDeviceConnectionLost;
    }

    public async Task<IReadOnlyList<BleDeviceInfo>> ScanAsync(TimeSpan duration, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        if (!_ble.IsAvailable)
        {
            throw new InvalidOperationException("Perangkat ini tidak mendukung Bluetooth Low Energy (BLE).");
        }

        if (_ble.State != BluetoothState.On)
        {
            throw new InvalidOperationException("Bluetooth HP sedang mati. Nyalakan Bluetooth dulu lalu coba scan lagi.");
        }

        var found = new Dictionary<Guid, BleDeviceInfo>();

        void OnDiscovered(object? sender, DeviceEventArgs args)
        {
            IDevice device = args.Device;
            string name = string.IsNullOrWhiteSpace(device.Name) ? "Perangkat BLE Tanpa Nama" : device.Name.Trim();
            bool isKeychain = name.Contains("SmartKeychain", StringComparison.OrdinalIgnoreCase)
                || name.Contains("Mimo", StringComparison.OrdinalIgnoreCase);

            // Tampilkan perangkat bernama atau perangkat SmartKeychain
            if (string.IsNullOrWhiteSpace(device.Name) && !isKeychain)
            {
                return;
            }

            lock (_discoveredDevices)
            {
                _discoveredDevices[device.Id] = device;
            }

            lock (found)
            {
                found[device.Id] = new BleDeviceInfo(device.Id, name, device.Rssi, isKeychain);
            }
        }

        _adapter.DeviceDiscovered += OnDiscovered;
        try
        {
            _adapter.ScanTimeout = (int)Math.Clamp(duration.TotalMilliseconds, 1500, 12000);
            _adapter.ScanMode = ScanMode.LowLatency;

            using var scanCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            scanCts.CancelAfter(_adapter.ScanTimeout + 500);

            await _adapter.StartScanningForDevicesAsync(cancellationToken: scanCts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Timeout scan selesai normal
        }
        finally
        {
            _adapter.DeviceDiscovered -= OnDiscovered;
            if (_adapter.IsScanning)
            {
                try
                {
                    await _adapter.StopScanningForDevicesAsync().ConfigureAwait(false);
                }
                catch
                {
                }
            }
        }

        lock (found)
        {
            return found.Values
                .OrderByDescending(d => d.IsSmartKeychain)
                .ThenByDescending(d => d.Rssi)
                .ToList();
        }
    }

    public override async Task ConnectAsync(string endpoint)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(endpoint);

        if (!Guid.TryParse(endpoint.Trim(), out Guid deviceId))
        {
            throw new ArgumentException("ID perangkat BLE tidak valid.", nameof(endpoint));
        }

        if (!_ble.IsAvailable || _ble.State != BluetoothState.On)
        {
            throw new InvalidOperationException("Bluetooth HP belum aktif.");
        }

        await _bleLock.WaitAsync().ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            await DisconnectCoreAsync().ConfigureAwait(false);

            IDevice? target;
            lock (_discoveredDevices)
            {
                _discoveredDevices.TryGetValue(deviceId, out target);
            }

            if (_adapter.IsScanning)
            {
                await _adapter.StopScanningForDevicesAsync().ConfigureAwait(false);
            }

            var connectParams = new ConnectParameters(autoConnect: false, forceBleTransport: true);
            target = target is not null
                ? await ConnectDiscoveredAsync(target, connectParams).ConfigureAwait(false)
                : await _adapter.ConnectToKnownDeviceAsync(deviceId, connectParams).ConfigureAwait(false);

            try
            {
                int mtu = await target.RequestMtuAsync(185).ConfigureAwait(false);
                _writeChunkBytes = mtu > 23 ? Math.Min(mtu - 3, 128) : DefaultWriteChunkBytes;
            }
            catch
            {
                _writeChunkBytes = DefaultWriteChunkBytes;
            }

            IService? service = await target.GetServiceAsync(UartServiceUuid).ConfigureAwait(false);
            if (service is null)
            {
                await _adapter.DisconnectDeviceAsync(target).ConfigureAwait(false);
                throw new InvalidOperationException("Service SmartKeychain BLE tidak ditemukan. Pastikan firmware ESP32 sudah memakai mode BLE.");
            }

            ICharacteristic? rx = await service.GetCharacteristicAsync(RxCharacteristicUuid).ConfigureAwait(false);
            ICharacteristic? tx = await service.GetCharacteristicAsync(TxCharacteristicUuid).ConfigureAwait(false);

            if (rx is null || tx is null)
            {
                await _adapter.DisconnectDeviceAsync(target).ConfigureAwait(false);
                throw new InvalidOperationException("Karakteristik RX/TX BLE pada ESP32 tidak lengkap.");
            }

            tx.ValueUpdated += OnTxValueUpdated;
            await tx.StartUpdatesAsync().ConfigureAwait(false);

            _device = target;
            _rxCharacteristic = rx;
            _txCharacteristic = tx;
            ActiveEndpoint = deviceId.ToString();
            ConnectedDeviceName = string.IsNullOrWhiteSpace(target.Name) ? "SmartKeychain BLE" : target.Name.Trim();
            IsConnected = true;
        }
        finally
        {
            ReleaseLockSafely();
        }
    }

    public override async Task DisconnectAsync()
    {
        if (_isDisposed)
        {
            return;
        }

        await _bleLock.WaitAsync().ConfigureAwait(false);
        try
        {
            await DisconnectCoreAsync().ConfigureAwait(false);
        }
        finally
        {
            ReleaseLockSafely();
        }
    }

    public override async Task SendRawDataAsync(string data)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        ArgumentNullException.ThrowIfNull(data);

        await _bleLock.WaitAsync().ConfigureAwait(false);
        try
        {
            if (!IsConnected || _rxCharacteristic is null || _device is null)
            {
                IsConnected = false;
                throw new InvalidOperationException("Perangkat BLE belum tersambung.");
            }

            byte[] bytes = Encoding.UTF8.GetBytes(data);
            int offset = 0;

            while (offset < bytes.Length)
            {
                int count = Math.Min(_writeChunkBytes, bytes.Length - offset);
                byte[] chunk = new byte[count];
                Buffer.BlockCopy(bytes, offset, chunk, 0, count);

                await _rxCharacteristic.WriteAsync(chunk).ConfigureAwait(false);
                offset += count;
            }
        }
        finally
        {
            ReleaseLockSafely();
        }
    }

    public override void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        base.Dispose();
        _adapter.DeviceDisconnected -= OnAdapterDeviceDisconnected;
        _adapter.DeviceConnectionLost -= OnAdapterDeviceConnectionLost;

        try
        {
            DisconnectCoreAsync().GetAwaiter().GetResult();
        }
        catch
        {
        }

        _bleLock.Dispose();
    }

    private async Task<IDevice> ConnectDiscoveredAsync(IDevice device, ConnectParameters connectParams)
    {
        await _adapter.ConnectToDeviceAsync(device, connectParams).ConfigureAwait(false);
        return device;
    }

    private async Task DisconnectCoreAsync()
    {
        ICharacteristic? tx = _txCharacteristic;
        IDevice? device = _device;

        _txCharacteristic = null;
        _rxCharacteristic = null;
        _device = null;
        IsConnected = false;
        ActiveEndpoint = string.Empty;
        ConnectedDeviceName = string.Empty;

        if (tx is not null)
        {
            tx.ValueUpdated -= OnTxValueUpdated;
            try
            {
                await tx.StopUpdatesAsync().ConfigureAwait(false);
            }
            catch
            {
            }
        }

        if (device is not null)
        {
            try
            {
                await _adapter.DisconnectDeviceAsync(device).ConfigureAwait(false);
            }
            catch
            {
            }
        }

        lock (_rxLock)
        {
            _rxBuffer.Clear();
        }
    }

    private void OnTxValueUpdated(object? sender, CharacteristicUpdatedEventArgs args)
    {
        if (_isDisposed)
        {
            return;
        }

        byte[]? raw = args.Characteristic?.Value;
        if (raw is null || raw.Length == 0)
        {
            return;
        }

        string chunk = Encoding.UTF8.GetString(raw);
        List<string>? lines = ExtractCompletedLines(chunk);
        if (lines is null)
        {
            return;
        }

        foreach (string line in lines)
        {
            OnDataReceived(line);
        }
    }

    private List<string>? ExtractCompletedLines(string chunk)
    {
        List<string>? completedLines = null;

        lock (_rxLock)
        {
            _rxBuffer.Append(chunk);

            string buffered = _rxBuffer.ToString();
            int startIndex = 0;
            int newlineIndex;

            while ((newlineIndex = buffered.IndexOf('\n', startIndex)) >= 0)
            {
                string line = buffered.Substring(startIndex, newlineIndex - startIndex).TrimEnd('\r');
                startIndex = newlineIndex + 1;

                if (!string.IsNullOrWhiteSpace(line))
                {
                    completedLines ??= new List<string>();
                    completedLines.Add(line);
                }
            }

            if (startIndex > 0)
            {
                _rxBuffer.Remove(0, startIndex);
            }
            else if (_rxBuffer.Length > MaxLineBufferLength)
            {
                _rxBuffer.Clear();
            }
        }

        return completedLines;
    }

    private void OnAdapterDeviceDisconnected(object? sender, DeviceEventArgs e)
    {
        HandleUnexpectedDisconnect(e.Device, "Koneksi BLE dengan ESP32 terputus.");
    }

    private void OnAdapterDeviceConnectionLost(object? sender, DeviceErrorEventArgs e)
    {
        HandleUnexpectedDisconnect(e.Device, "Sinyal BLE dengan ESP32 hilang.");
    }

    private void HandleUnexpectedDisconnect(IDevice? device, string reason)
    {
        if (_isDisposed || device is null || _device is null || device.Id != _device.Id)
        {
            return;
        }

        if (_txCharacteristic is not null)
        {
            _txCharacteristic.ValueUpdated -= OnTxValueUpdated;
        }

        _txCharacteristic = null;
        _rxCharacteristic = null;
        _device = null;
        IsConnected = false;
        ActiveEndpoint = string.Empty;
        ConnectedDeviceName = string.Empty;

        ConnectionLost?.Invoke(this, reason);
    }

    private void ReleaseLockSafely()
    {
        try
        {
            _bleLock.Release();
        }
        catch (ObjectDisposedException)
        {
        }
    }
}
