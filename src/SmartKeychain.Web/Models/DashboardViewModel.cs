namespace SmartKeychain.Web.Models;

using SmartKeychain.Core.Models;

// Data yang dibutuhkan halaman dasbor (ViewModel, bukan model domain)
public class DashboardViewModel
{
    public RobotEmotion CurrentEmotion { get; init; }
    public DeviceMode CurrentMode { get; init; }
    public ExpressionChangeMode ChangeMode { get; init; }
    public int IntervalSeconds { get; init; }

    public IReadOnlyList<EmotionOption> Emotions { get; init; } = DisplayOptions.Emotions;
    public IReadOnlyList<ModeOption> Modes { get; init; } = DisplayOptions.Modes;
    public IReadOnlyList<ChangeModeOption> ChangeModes { get; init; } = DisplayOptions.ChangeModes;
    public IReadOnlyList<int> IntervalOptions { get; init; } = DisplayOptions.IntervalOptions;

    public string? ErrorMessage { get; init; }

    public bool IsConnected { get; init; }
    public string PortName { get; init; } = string.Empty;
    public string SelectedPort { get; init; } = string.Empty;
    public IReadOnlyList<string> AvailablePorts { get; init; } = Array.Empty<string>();

    public bool IsRandom => ChangeMode == ExpressionChangeMode.Random;

    public string CurrentEmotionLabel => DisplayOptions.LabelOf(CurrentEmotion);
    public string CurrentModeLabel => DisplayOptions.LabelOf(CurrentMode);
    public string ChangeLabel => DisplayOptions.DescribeChange(ChangeMode, IntervalSeconds);
    public string PreviewDescription => DisplayOptions.DescribePreview(CurrentMode, CurrentEmotion);
}
