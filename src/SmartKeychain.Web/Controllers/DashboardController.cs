namespace SmartKeychain.Web.Controllers;

using Microsoft.AspNetCore.Mvc;
using SmartKeychain.Core.Models;
using SmartKeychain.Web.Models;
using SmartKeychain.Web.Services;

public class DashboardController : Controller
{
    private const string ErrorKey = "Error";

    private readonly DashboardState _state;

    public DashboardController(DashboardState state)
    {
        _state = state ?? throw new ArgumentNullException(nameof(state));
    }

    [HttpGet]
    public IActionResult Index()
    {
        DashboardSnapshot snapshot = _state.GetSnapshot();

        var viewModel = new DashboardViewModel
        {
            CurrentEmotion = snapshot.Emotion,
            CurrentMode = snapshot.Mode,
            ChangeMode = snapshot.ChangeMode,
            IntervalSeconds = snapshot.IntervalSeconds,
            ErrorMessage = TempData[ErrorKey] as string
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
            previewDescription = DisplayOptions.DescribePreview(snapshot.Mode, snapshot.Emotion)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SetEmotion(RobotEmotion emotion)
    {
        if (!ModelState.IsValid || !DisplayOptions.IsAllowed(emotion))
        {
            TempData[ErrorKey] = "Ekspresi yang dipilih tidak tersedia. Coba pilih lagi dari daftar.";
            return RedirectToAction(nameof(Index));
        }

        _state.SetEmotion(emotion);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SetMode(DeviceMode mode)
    {
        if (!ModelState.IsValid || !DisplayOptions.IsAllowed(mode))
        {
            TempData[ErrorKey] = "Mode layar yang dipilih tidak tersedia. Coba pilih Wajah atau Jam.";
            return RedirectToAction(nameof(Index));
        }

        _state.SetMode(mode);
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

    public IActionResult Error()
    {
        return View();
    }
}
