namespace SmartKeychain.Hardware.Channels;

using System.IO.Ports;
using System.Text;
using SmartKeychain.Core.Channels;

// INHERITANCE: SerialPortChannel mewarisi BaseCommunicationChannel
public class SerialPortChannel : BaseCommunicationChannel
{
    public const int DefaultBaudRate = 115200;
    private const int DefaultReadTimeoutMs = 500;
    private const int DefaultWriteTimeoutMs = 1000;
    private const int MaxLineBufferLength = 4096;

    private readonly int _baudRate;
    private readonly bool _dtrEnable;
    private readonly bool _rtsEnable;
    private readonly object _rxLock = new object();
    private readonly SemaphoreSlim _portLock = new SemaphoreSlim(1, 1);
    private readonly StringBuilder _rxBuffer = new StringBuilder();

    private SerialPort? _serialPort;

    public int BaudRate => _baudRate;

    public SerialPortChannel(
        int baudRate = DefaultBaudRate,
        bool dtrEnable = true,
        bool rtsEnable = true)
    {
        if (baudRate <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(baudRate), "Baud rate harus lebih dari 0.");
        }

        _baudRate = baudRate;
        _dtrEnable = dtrEnable;
        _rtsEnable = rtsEnable;
    }

    /// <summary>
    /// Mengembalikan daftar nama port serial (COM / tty) yang terdeteksi di sistem.
    /// </summary>
    public static string[] GetAvailablePortNames() => SerialPort.GetPortNames();

    public override async Task ConnectAsync(string endpoint)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(endpoint);

        string portName = endpoint.Trim();

        await _portLock.WaitAsync().ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            ClosePortCore();

            SerialPort port = new SerialPort(portName, _baudRate, Parity.None, 8, StopBits.One)
            {
                Encoding = Encoding.UTF8,
                NewLine = "\n",
                ReadTimeout = DefaultReadTimeoutMs,
                WriteTimeout = DefaultWriteTimeoutMs,
                Handshake = Handshake.None,
                DtrEnable = _dtrEnable,
                RtsEnable = _rtsEnable
            };

            port.DataReceived += OnSerialDataReceived;

            try
            {
                port.Open();
            }
            catch
            {
                port.DataReceived -= OnSerialDataReceived;
                port.Dispose();
                throw;
            }

            _serialPort = port;
            ActiveEndpoint = portName;
            IsConnected = true;
        }
        finally
        {
            ReleasePortLockSafely();
        }
    }

    public override async Task DisconnectAsync()
    {
        if (_isDisposed)
        {
            return;
        }

        await _portLock.WaitAsync().ConfigureAwait(false);
        try
        {
            ClosePortCore();
        }
        finally
        {
            ReleasePortLockSafely();
        }
    }

    public override async Task SendRawDataAsync(string data)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        ArgumentNullException.ThrowIfNull(data);

        await _portLock.WaitAsync().ConfigureAwait(false);
        try
        {
            if (!IsConnected || _serialPort is null || !_serialPort.IsOpen)
            {
                IsConnected = false;
                throw new InvalidOperationException("Port belum dibuka!");
            }

            _serialPort.Write(data);
        }
        catch (Exception ex) when (ex is InvalidOperationException || ex is IOException || ex is UnauthorizedAccessException)
        {
            if (_serialPort is null || !_serialPort.IsOpen)
            {
                IsConnected = false;
            }

            throw;
        }
        finally
        {
            ReleasePortLockSafely();
        }
    }

    public override void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        base.Dispose();
        ClosePortCore();
        _portLock.Dispose();
    }

    private void ClosePortCore()
    {
        SerialPort? port = _serialPort;
        _serialPort = null;

        if (port is not null)
        {
            port.DataReceived -= OnSerialDataReceived;
            try
            {
                if (port.IsOpen)
                {
                    port.Close();
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException)
            {
                // Abaikan error penutupan jika kabel USB sudah dicabut lebih dulu
            }
            finally
            {
                port.Dispose();
            }
        }

        lock (_rxLock)
        {
            _rxBuffer.Clear();
        }

        IsConnected = false;
        ActiveEndpoint = string.Empty;
    }

    private void OnSerialDataReceived(object sender, SerialDataReceivedEventArgs e)
    {
        if (_isDisposed || sender is not SerialPort port)
        {
            return;
        }

        string chunk;
        try
        {
            if (!port.IsOpen)
            {
                return;
            }

            chunk = port.ReadExisting();
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException || ex is ObjectDisposedException)
        {
            return;
        }

        if (string.IsNullOrEmpty(chunk))
        {
            return;
        }

        List<string>? completedLines = ExtractCompletedLines(chunk);
        if (completedLines is null)
        {
            return;
        }

        foreach (string line in completedLines)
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

    private void ReleasePortLockSafely()
    {
        try
        {
            _portLock.Release();
        }
        catch (ObjectDisposedException)
        {
        }
    }
}

// INHERITANCE KEDUA: MockChannel untuk simulator di laptop
public class MockCommunicationChannel : BaseCommunicationChannel
{
    public override async Task ConnectAsync(string endpoint)
    {
        ActiveEndpoint = "VIRTUAL_EMULATOR";
        IsConnected = true;
        Console.WriteLine("[Mock] Simulator hardware aktif.");
        await Task.CompletedTask;
    }

    public override async Task DisconnectAsync()
    {
        IsConnected = false;
        await Task.CompletedTask;
    }

    public override async Task SendRawDataAsync(string data)
    {
        Console.WriteLine($"[Mock Echo] Menerima data di layar simulator: {data}");
        await Task.CompletedTask;
    }

    // Method khusus simulator untuk memicu penekanan tombol fisik secara buatan
    public void TriggerVirtualButtonPress()
    {
        // Memanggil protected method milik kelas induk
        OnDataReceived("EVT:BTN:CLICK");
    }
}
