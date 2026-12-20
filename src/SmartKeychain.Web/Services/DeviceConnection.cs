namespace SmartKeychain.Web.Services;

using SmartKeychain.Core.Models;
using SmartKeychain.Core.Services;
using SmartKeychain.Hardware.Channels;

// Jembatan antara dasbor dan ESP32.
// DashboardState tetap jadi sumber data tampilan; kelas ini meneruskan perubahannya
// ke KeychainController (yang mengirim FACE:/MODE:/TIME: lewat port serial),
// dan sebaliknya mengabarkan ke DashboardState saat tombol di alat ditekan.
public class DeviceConnection : IDisposable
{
    private readonly KeychainController _controller;
    private readonly DashboardState _state;
    private readonly ILogger<DeviceConnection> _logger;
    private readonly SemaphoreSlim _lock = new SemaphoreSlim(1, 1);

    private string _portName = string.Empty;
    private string _lastPortName = string.Empty;

    public DeviceConnection(KeychainController controller, DashboardState state, ILogger<DeviceConnection> logger)
    {
        _controller = controller ?? throw new ArgumentNullException(nameof(controller));
        _state = state ?? throw new ArgumentNullException(nameof(state));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _controller.ButtonClicked += OnButtonClicked;
        _controller.DeviceReady += OnDeviceReady;
    }

    public bool IsConnected => _controller.IsConnected;

    public string PortName => IsConnected ? _portName : string.Empty;

    // Port terakhir yang dipakai, supaya pilihan di dasbor tidak perlu diulang
    public string LastPortName => _lastPortName;

    public IReadOnlyList<string> GetAvailablePorts()
    {
        try
        {
            return SerialPortChannel.GetAvailablePortNames()
                .Distinct()
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Gagal membaca daftar port serial");
            return Array.Empty<string>();
        }
    }

    // Mengembalikan null jika berhasil, atau pesan error yang bisa langsung ditampilkan
    public async Task<string?> ConnectAsync(string portName)
    {
        if (string.IsNullOrWhiteSpace(portName))
        {
            return "Pilih port ESP32 dulu (misalnya COM4).";
        }

        portName = portName.Trim();

        await _lock.WaitAsync();
        try
        {
            await _controller.ConnectAsync(portName);
            _portName = portName;
            _lastPortName = portName;
            _logger.LogInformation("Tersambung ke ESP32 di {Port}", portName);
        }
        catch (UnauthorizedAccessException)
        {
            return $"{portName} sedang dipakai program lain. Tutup Serial Monitor di Arduino IDE, lalu klik Hubungkan lagi.";
        }
        catch (IOException)
        {
            return $"{portName} tidak ditemukan. Cek kabel USB, lalu muat ulang daftar port.";
        }
        catch (ArgumentException)
        {
            return $"Nama port \"{portName}\" tidak valid. Pilih port dari daftar.";
        }
        finally
        {
            _lock.Release();
        }

        // Kirim ekspresi, mode, dan jam yang sedang tampil di dasbor supaya alat langsung sama
        return await ApplyAsync(_state.GetSnapshot(), force: true);
    }

    public async Task DisconnectAsync()
    {
        await _lock.WaitAsync();
        try
        {
            await _controller.DisconnectAsync();
            _portName = string.Empty;
            _logger.LogInformation("Koneksi ESP32 diputus");
        }
        finally
        {
            _lock.Release();
        }
    }

    // Meneruskan state dasbor ke alat. Hanya mengirim yang berubah, kecuali force = true.
    public async Task<string?> ApplyAsync(DashboardSnapshot snapshot, bool force = false)
    {
        if (!IsConnected)
        {
            return null;
        }

        await _lock.WaitAsync();
        try
        {
            if (force)
            {
                await _controller.SyncTimeAsync();
            }

            if (snapshot.Mode == DeviceMode.Face)
            {
                if (force
                    || _controller.CurrentMode != DeviceMode.Face
                    || _controller.CurrentEmotion != snapshot.Emotion)
                {
                    await _controller.SetEmotionAsync(snapshot.Emotion);
                }
            }
            else
            {
                if (force)
                {
                    // Disiapkan dulu supaya saat kembali ke mode wajah ekspresinya sudah benar
                    await _controller.SetEmotionAsync(snapshot.Emotion);
                }

                if (force || _controller.CurrentMode != snapshot.Mode)
                {
                    await _controller.SyncTimeAsync();
                    await _controller.SetModeAsync(snapshot.Mode);
                }
            }

            return null;
        }
        catch (Exception ex) when (ex is IOException
                                   || ex is InvalidOperationException
                                   || ex is UnauthorizedAccessException
                                   || ex is TimeoutException)
        {
            _logger.LogWarning(ex, "Gagal mengirim perintah ke ESP32");
            await DisconnectQuietlyAsync();
            return "Perintah gagal dikirim, koneksi ke ESP32 terputus. Cek kabel USB, lalu klik Hubungkan lagi.";
        }
        finally
        {
            _lock.Release();
        }
    }

    public void Dispose()
    {
        _controller.ButtonClicked -= OnButtonClicked;
        _controller.DeviceReady -= OnDeviceReady;
        _lock.Dispose();
    }

    private async Task DisconnectQuietlyAsync()
    {
        try
        {
            await _controller.DisconnectAsync();
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Port sudah tertutup");
        }

        _portName = string.Empty;
    }

    // Tombol di alat ditekan: KeychainController sudah mengganti mode (wajah <-> jam)
    // dan mengirim MODE: ke ESP32. Dasbor cukup ikut mencatat mode barunya.
    private void OnButtonClicked(object? sender, EventArgs e)
    {
        _state.SetMode(_controller.CurrentMode);
        _logger.LogInformation("Tombol alat ditekan, mode sekarang {Mode}", _controller.CurrentMode);
    }

    // ESP32 baru menyala/restart. KeychainController otomatis mengirim ulang state-nya.
    private void OnDeviceReady(object? sender, EventArgs e)
    {
        _logger.LogInformation("ESP32 siap (EVT:DEVICE:READY)");
    }
}
