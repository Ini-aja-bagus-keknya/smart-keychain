namespace SmartKeychain.Web.Models;

using SmartKeychain.Core.Models;

public record EmotionOption(RobotEmotion Value, string Label);

public record ModeOption(DeviceMode Value, string Label);

public record ChangeModeOption(ExpressionChangeMode Value, string Label);

// Daftar pilihan yang boleh muncul di dasbor.
// Hanya ekspresi mata dan mode jam yang ditampilkan.
public static class DisplayOptions
{
    public const int DefaultIntervalSeconds = 10;

    public static IReadOnlyList<EmotionOption> Emotions { get; } = new List<EmotionOption>
    {
        new EmotionOption(RobotEmotion.Normal, "Normal"),
        new EmotionOption(RobotEmotion.Happy, "Senang"),
        new EmotionOption(RobotEmotion.Sleepy, "Mengantuk"),
        new EmotionOption(RobotEmotion.Blink, "Berkedip"),
        new EmotionOption(RobotEmotion.Wink, "Kedip sebelah"),
        new EmotionOption(RobotEmotion.Dizzy, "Pusing"),
        new EmotionOption(RobotEmotion.Angry, "Marah")
    };

    public static IReadOnlyList<ModeOption> Modes { get; } = new List<ModeOption>
    {
        new ModeOption(DeviceMode.Face, "Wajah"),
        new ModeOption(DeviceMode.Clock, "Jam")
    };

    public static IReadOnlyList<ChangeModeOption> ChangeModes { get; } = new List<ChangeModeOption>
    {
        new ChangeModeOption(ExpressionChangeMode.Manual, "Manual"),
        new ChangeModeOption(ExpressionChangeMode.Random, "Acak otomatis")
    };

    // Jeda pergantian ekspresi acak, dalam detik
    public static IReadOnlyList<int> IntervalOptions { get; } = new List<int> { 5, 10, 30, 60 };

    public static bool IsAllowed(RobotEmotion emotion) => Emotions.Any(e => e.Value == emotion);

    public static bool IsAllowed(DeviceMode mode) => Modes.Any(m => m.Value == mode);

    public static bool IsAllowed(ExpressionChangeMode changeMode) => ChangeModes.Any(c => c.Value == changeMode);

    public static bool IsAllowedInterval(int seconds) => IntervalOptions.Contains(seconds);

    public static string LabelOf(RobotEmotion emotion) =>
        Emotions.FirstOrDefault(e => e.Value == emotion)?.Label ?? emotion.ToString();

    public static string LabelOf(DeviceMode mode) =>
        Modes.FirstOrDefault(m => m.Value == mode)?.Label ?? mode.ToString();

    public static string DescribeChange(ExpressionChangeMode changeMode, int intervalSeconds) =>
        changeMode == ExpressionChangeMode.Random ? $"Acak tiap {intervalSeconds} detik" : "Manual";

    public static string DescribePreview(DeviceMode mode, RobotEmotion emotion) =>
        mode == DeviceMode.Clock ? "Layar menampilkan jam" : $"Layar menampilkan ekspresi {LabelOf(emotion)}";
}
