namespace SmartKeychain.Mobile.Services;

using SmartKeychain.Core.Models;
using SmartKeychain.Mobile.Models;

public record DashboardSnapshot(
    RobotEmotion Emotion,
    DeviceMode Mode,
    ExpressionChangeMode ChangeMode,
    int IntervalSeconds,
    bool HasCustomImage,
    bool TouchEnabled,
    bool IsAnimationPlaying,
    int? BatteryPercentage)
{
    public bool IsLowBattery => BatteryPercentage.HasValue && BatteryPercentage.Value <= 15;
}

public sealed class MobileDashboardState
{
    public const int IdleSleepySeconds = 15;

    private readonly object _lock = new();
    private RobotEmotion _currentEmotion = RobotEmotion.Normal;
    private DeviceMode _currentMode = DeviceMode.Face;
    private ExpressionChangeMode _changeMode = ExpressionChangeMode.Manual;
    private int _intervalSeconds = DisplayOptions.DefaultIntervalSeconds;
    private DateTimeOffset _nextRandomChange = DateTimeOffset.MaxValue;
    private DateTimeOffset _lastActivityUtc = DateTimeOffset.UtcNow;
    private byte[]? _customImageBitmap;
    private bool _touchEnabled = true;
    private bool _isAnimationPlaying = true;
    private int? _batteryPercentage;

    public DashboardSnapshot GetSnapshot()
    {
        lock (_lock)
        {
            return new DashboardSnapshot(
                _currentEmotion,
                _currentMode,
                _changeMode,
                _intervalSeconds,
                _customImageBitmap is not null,
                _touchEnabled,
                _isAnimationPlaying,
                _batteryPercentage);
        }
    }

    public byte[]? GetCustomImageBitmap()
    {
        lock (_lock)
        {
            return _customImageBitmap is null ? null : (byte[])_customImageBitmap.Clone();
        }
    }

    public void SetCustomImageBitmap(byte[] bitmap1024, bool switchToImageMode = true)
    {
        lock (_lock)
        {
            _customImageBitmap = (byte[])bitmap1024.Clone();
            if (switchToImageMode)
            {
                _currentMode = DeviceMode.Image;
            }
        }
    }

    public void SetEmotion(RobotEmotion emotion)
    {
        lock (_lock)
        {
            _currentEmotion = emotion;
            _currentMode = DeviceMode.Face;
            _changeMode = ExpressionChangeMode.Manual;
            _lastActivityUtc = DateTimeOffset.UtcNow;
        }
    }

    public bool TrySetIdleSleepyFromDevice()
    {
        lock (_lock)
        {
            if (_currentMode != DeviceMode.Face)
            {
                return false;
            }

            _currentEmotion = RobotEmotion.Sleepy;
            return true;
        }
    }

    public void SetMode(DeviceMode mode)
    {
        lock (_lock)
        {
            _currentMode = mode;
            if (mode == DeviceMode.Face)
            {
                _lastActivityUtc = DateTimeOffset.UtcNow;
            }
        }
    }

    public void SetTouchEnabled(bool enabled)
    {
        lock (_lock)
        {
            _touchEnabled = enabled;
        }
    }

    public void SetAnimationPlaying(bool playing)
    {
        lock (_lock)
        {
            _isAnimationPlaying = playing;
            if (playing)
            {
                _lastActivityUtc = DateTimeOffset.UtcNow;
            }
        }
    }

    public void SetBatteryPercentage(int? percent)
    {
        lock (_lock)
        {
            _batteryPercentage = percent.HasValue ? Math.Clamp(percent.Value, 0, 100) : null;
        }
    }

    public void SetChangeMode(ExpressionChangeMode changeMode, int intervalSeconds, DateTimeOffset now)
    {
        lock (_lock)
        {
            _changeMode = changeMode;
            _intervalSeconds = intervalSeconds;
            _nextRandomChange = now.AddSeconds(intervalSeconds);
            _lastActivityUtc = now;
        }
    }

    public bool TryApplyIdleSleepy(DateTimeOffset now)
    {
        lock (_lock)
        {
            // Hanya berlaku di mode Wajah (tidak berlaku di mode Jam atau Gambar)
            if (_currentMode != DeviceMode.Face
                || _changeMode != ExpressionChangeMode.Manual
                || !_isAnimationPlaying
                || _currentEmotion == RobotEmotion.Sleepy)
            {
                return false;
            }

            if ((now - _lastActivityUtc).TotalSeconds < IdleSleepySeconds)
            {
                return false;
            }

            _currentEmotion = RobotEmotion.Sleepy;
            return true;
        }
    }

    public bool TryApplyRandomExpression(DateTimeOffset now, Random random)
    {
        lock (_lock)
        {
            if (_changeMode != ExpressionChangeMode.Random
                || _currentMode != DeviceMode.Face
                || !_isAnimationPlaying
                || now < _nextRandomChange)
            {
                return false;
            }

            List<EmotionOption> candidates = DisplayOptions.Emotions
                .Where(e => e.Value != _currentEmotion)
                .ToList();

            _currentEmotion = candidates[random.Next(candidates.Count)].Value;
            _nextRandomChange = now.AddSeconds(_intervalSeconds);
            _lastActivityUtc = now;
            return true;
        }
    }
}
