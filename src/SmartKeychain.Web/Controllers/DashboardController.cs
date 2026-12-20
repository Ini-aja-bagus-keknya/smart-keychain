namespace SmartKeychain.Web.Controllers;

using Microsoft.AspNetCore.Mvc;
using SmartKeychain.Core.Models;
using SmartKeychain.Web.Models;
using SmartKeychain.Web.Services;

public class DashboardController : Controller
{
    private const string ErrorKey = "Error";

    private readonly DashboardState _state;
    private readonly DeviceConnection _device;

    public DashboardController(DashboardState state, DeviceConnection device)
    {
        _state = state ?? throw new ArgumentNullException(nameof(state));
        _device = device ?? throw new ArgumentNullException(nameof(device));
    }

    [HttpGet]
    public IActionResult Index()
    {
        DashboardSnapshot snapshot = _state.GetSnapshot();
        IReadOnlyList<string> ports = _device.IsConnected ? Array.Empty<string>() : _device.GetAvailablePorts();

        var viewModel = new DashboardViewModel
        {
            CurrentEmotion = snapshot.Emotion,
            CurrentMode = snapshot.Mode,
            ChangeMode = snapshot.ChangeMode,
            IntervalSeconds = snapshot.IntervalSeconds,
            ErrorMessage = TempData[ErrorKey] as string,
            IsConnected = _device.IsConnected,
            PortName = _device.PortName,
            AvailablePorts = ports,
            SelectedPort = ports.Contains(_device.LastPortName) ? _device.LastPortName : ports.FirstOrDefault() ?? string.Empty
        };

        return View(viewModel);
    }

    // Status terbaru dalam bentuk JSON, dipakai halaman untuk mengikuti ekspresi acak
    [HttpGet]
    public IActionResult Status()
    {
        DashboardSnapshot snapshot = _state.GetSnapshot();

        return Json(new
        {
            emotion = snapshot.Emotion.ToString(),
            emotionLabel = DisplayOptions.LabelOf(snapshot.Emotion),
            mode = snapshot.Mode.ToString(),
            changeMode = snapshot.ChangeMode.ToString(),
            previewDescription = DisplayOptions.DescribePreview(snapshot.Mode, snapshot.Emotion),
            connected = _device.IsConnected,
            port = _device.PortName
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetEmotion(RobotEmotion emotion)
    {
        if (!ModelState.IsValid || !DisplayOptions.IsAllowed(emotion))
        {
            TempData[ErrorKey] = "Ekspresi yang dipilih tidak tersedia. Coba pilih lagi dari daftar.";
            return RedirectToAction(nameof(Index));
        }

        _state.SetEmotion(emotion);
        await SendToDeviceAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetMode(DeviceMode mode)
    {
        if (!ModelState.IsValid || !DisplayOptions.IsAllowed(mode))
        {
            TempData[ErrorKey] = "Mode layar yang dipilih tidak tersedia. Coba pilih Wajah atau Jam.";
            return RedirectToAction(nameof(Index));
        }

        _state.SetMode(mode);
        await SendToDeviceAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SetChangeMode(ExpressionChangeMode changeMode, int intervalSeconds)
    {
        if (!ModelState.IsValid
            || !DisplayOptions.IsAllowed(changeMode)
            || !DisplayOptions.IsAllowedInterval(intervalSeconds))
        {
            TempData[ErrorKey] = "Pengaturan pergantian ekspresi tidak valid. Pilih Manual atau Acak otomatis dengan jeda yang tersedia.";
            return RedirectToAction(nameof(Index));
        }

        _state.SetChangeMode(changeMode, intervalSeconds, DateTimeOffset.UtcNow);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Connect(string? portName)
    {
        string? error = await _device.ConnectAsync(portName ?? string.Empty);
        if (error is not null)
        {
            TempData[ErrorKey] = error;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Disconnect()
    {
        await _device.DisconnectAsync();
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Error()
    {
        return View();
    }

    // Teruskan perubahan ke ESP32 (tidak melakukan apa-apa jika belum tersambung)
    private async Task SendToDeviceAsync()
    {
        string? error = await _device.ApplyAsync(_state.GetSnapshot());
        if (error is not null)
        {
            TempData[ErrorKey] = error;
        }
    }
}
