namespace SmartKeychain.Core.Services;

using System.Globalization;
using SmartKeychain.Core.Models;

/// <summary>
/// Mengonversi perintah domain menjadi payload protokol serial dan mem-parse event masuk dari ESP32.
/// </summary>
public static class ProtocolFormatter
{
    private const string ButtonClickEvent = "EVT:BTN:CLICK";
    private const string ButtonHoldEvent = "EVT:BTN:HOLD";
    private const string DeviceReadyEvent = "EVT:DEVICE:READY";

    /// <summary>
    /// Mengubah <see cref="RobotEmotion"/> menjadi format perintah <c>FACE:&lt;EMOTION&gt;\n</c>.
    /// </summary>
    public static string FormatEmotion(RobotEmotion emotion)
    {
        if (!Enum.IsDefined(emotion))
        {
            throw new ArgumentOutOfRangeException(nameof(emotion), emotion, "Nilai RobotEmotion tidak dikenal.");
        }

        return $"FACE:{emotion.ToString().ToUpperInvariant()}\n";
    }

    /// <summary>
    /// Mengubah <see cref="DeviceMode"/> menjadi format perintah <c>MODE:&lt;MODE&gt;\n</c>.
    /// </summary>
    public static string FormatMode(DeviceMode mode)
    {
        if (!Enum.IsDefined(mode))
        {
            throw new ArgumentOutOfRangeException(nameof(mode), mode, "Nilai DeviceMode tidak dikenal.");
        }

        return $"MODE:{mode.ToString().ToUpperInvariant()}\n";
    }

    /// <summary>
    /// Mengubah waktu lokal menjadi format perintah <c>TIME:&lt;YYYY-MM-DD&gt;|&lt;HH:MM:SS&gt;\n</c>.
    /// </summary>
    public static string FormatTime(DateTime localTime)
    {
        return string.Create(
            CultureInfo.InvariantCulture,
            $"TIME:{localTime:yyyy-MM-dd}|{localTime:HH:mm:ss}\n");
    }

    /// <summary>
    /// Mengubah metadata media menjadi format perintah <c>MEDIA:&lt;Artist&gt;|&lt;Title&gt;|&lt;DurationSec&gt;|&lt;PositionSec&gt;|&lt;State&gt;\n</c>.
    /// </summary>
    public static string FormatMedia(MediaTrackInfo track)
    {
        ArgumentNullException.ThrowIfNull(track);

        string artist = SanitizeField(track.Artist);
        string title = SanitizeField(track.Title);
        string state = track.IsPlaying ? "PLAY" : "PAUSE";

        return string.Create(
            CultureInfo.InvariantCulture,
            $"MEDIA:{artist}|{title}|{track.DurationSec}|{track.PositionSec}|{state}\n");
    }

    /// <summary>
    /// Mem-parse satu baris pesan dari ESP32 menjadi <see cref="DeviceEvent"/>.
    /// </summary>
    public static bool TryParseEvent(string? rawMessage, out DeviceEvent deviceEvent)
    {
        deviceEvent = DeviceEvent.Unknown;
        if (string.IsNullOrWhiteSpace(rawMessage))
        {
            return false;
        }

        string normalized = rawMessage.Trim();

        if (string.Equals(normalized, ButtonClickEvent, StringComparison.OrdinalIgnoreCase))
        {
            deviceEvent = DeviceEvent.ButtonClick;
            return true;
        }

        if (string.Equals(normalized, ButtonHoldEvent, StringComparison.OrdinalIgnoreCase))
        {
            deviceEvent = DeviceEvent.ButtonHold;
            return true;
        }

        if (string.Equals(normalized, DeviceReadyEvent, StringComparison.OrdinalIgnoreCase))
        {
            deviceEvent = DeviceEvent.DeviceReady;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Mem-parse satu baris pesan dari ESP32 dan mengembalikan <see cref="DeviceEvent.Unknown"/> jika tidak dikenal.
    /// </summary>
    public static DeviceEvent ParseEvent(string? rawMessage)
    {
        return TryParseEvent(rawMessage, out DeviceEvent deviceEvent)
            ? deviceEvent
            : DeviceEvent.Unknown;
    }

    private static string SanitizeField(string value)
    {
        return value
            .Replace('|', ' ')
            .Replace('\r', ' ')
            .Replace('\n', ' ')
            .Trim();
    }
}
