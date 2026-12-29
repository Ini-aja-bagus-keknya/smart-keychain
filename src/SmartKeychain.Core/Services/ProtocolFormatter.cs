namespace SmartKeychain.Core.Services;

using System.Globalization;
using SmartKeychain.Core.Models;

/// <summary>
/// Mengonversi perintah domain menjadi payload protokol serial/BLE dan mem-parse event masuk dari ESP32.
/// </summary>
public static class ProtocolFormatter
{
    public const int ImageWidth = 128;
    public const int ImageHeight = 64;
    public const int ImageByteLength = (ImageWidth * ImageHeight) / 8; // 1024 byte
    public const int ImageChunkBytes = 128;

    private const string ButtonClickEvent = "EVT:BTN:CLICK";
    private const string ButtonHoldEvent = "EVT:BTN:HOLD";
    private const string DeviceReadyEvent = "EVT:DEVICE:READY";
    private const string TouchPetEvent = "EVT:TOUCH:PET";
    private const string TouchSingleTapEvent = "EVT:TOUCH:TAP1";
    private const string TouchMultiTapEvent = "EVT:TOUCH:MULTITAP";
    private const string TouchRapidTapEvent = "EVT:TOUCH:ANGRY";
    private const string IdleSleepyEvent = "EVT:IDLE:SLEEPY";
    private const string BatteryEventPrefix = "EVT:BAT:";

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
    /// Mengubah status aktif sensor sentuh menjadi format perintah <c>TOUCH:&lt;ON/OFF&gt;\n</c>.
    /// </summary>
    public static string FormatTouchEnabled(bool enabled)
    {
        return enabled ? "TOUCH:ON\n" : "TOUCH:OFF\n";
    }

    /// <summary>
    /// Mengubah status animasi menjadi format perintah <c>ANIM:&lt;PLAY/PAUSE&gt;\n</c>.
    /// </summary>
    public static string FormatAnimationPlaying(bool playing)
    {
        return playing ? "ANIM:PLAY\n" : "ANIM:PAUSE\n";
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
    /// Memecah bitmap OLED 128x64 (1024 byte, 1-bit MSB-first) menjadi daftar baris perintah <c>IMG:&lt;offset&gt;:&lt;hex&gt;\n</c>.
    /// </summary>
    public static IReadOnlyList<string> FormatImageChunks(ReadOnlySpan<byte> bitmap1024)
    {
        if (bitmap1024.Length != ImageByteLength)
        {
            throw new ArgumentException($"Bitmap OLED harus tepat {ImageByteLength} byte (128x64 1-bit).", nameof(bitmap1024));
        }

        var chunks = new List<string>(ImageByteLength / ImageChunkBytes);
        for (int offset = 0; offset < bitmap1024.Length; offset += ImageChunkBytes)
        {
            int length = Math.Min(ImageChunkBytes, bitmap1024.Length - offset);
            string hex = Convert.ToHexString(bitmap1024.Slice(offset, length));
            chunks.Add($"IMG:{offset}:{hex}\n");
        }

        return chunks;
    }

    /// <summary>
    /// Mem-parse event baterai <c>EVT:BAT:&lt;-1..100&gt;</c>. Mengembalikan null untuk -1 (sensor belum terpasang).
    /// </summary>
    public static bool TryParseBatteryEvent(string? rawMessage, out int? batteryPercent)
    {
        batteryPercent = null;
        if (string.IsNullOrWhiteSpace(rawMessage))
        {
            return false;
        }

        string normalized = rawMessage.Trim();
        if (!normalized.StartsWith(BatteryEventPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        string valuePart = normalized.Substring(BatteryEventPrefix.Length).Trim();
        if (!int.TryParse(valuePart, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
        {
            return false;
        }

        if (parsed < 0)
        {
            batteryPercent = null;
            return true;
        }

        batteryPercent = Math.Clamp(parsed, 0, 100);
        return true;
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

        if (string.Equals(normalized, TouchPetEvent, StringComparison.OrdinalIgnoreCase))
        {
            deviceEvent = DeviceEvent.TouchPet;
            return true;
        }

        if (string.Equals(normalized, TouchSingleTapEvent, StringComparison.OrdinalIgnoreCase))
        {
            deviceEvent = DeviceEvent.TouchSingleTap;
            return true;
        }

        if (string.Equals(normalized, TouchMultiTapEvent, StringComparison.OrdinalIgnoreCase))
        {
            deviceEvent = DeviceEvent.TouchMultiTap;
            return true;
        }

        if (string.Equals(normalized, TouchRapidTapEvent, StringComparison.OrdinalIgnoreCase))
        {
            deviceEvent = DeviceEvent.TouchRapidTap;
            return true;
        }

        if (string.Equals(normalized, IdleSleepyEvent, StringComparison.OrdinalIgnoreCase))
        {
            deviceEvent = DeviceEvent.IdleSleepy;
            return true;
        }

        if (TryParseBatteryEvent(normalized, out _))
        {
            deviceEvent = DeviceEvent.BatteryUpdated;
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
}
