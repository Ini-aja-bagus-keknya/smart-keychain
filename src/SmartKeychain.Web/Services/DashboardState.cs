namespace SmartKeychain.Web.Services;

using SmartKeychain.Core.Models;
using SmartKeychain.Web.Models;

// Potret state pada satu waktu, supaya semua nilai dibaca bersamaan
public record DashboardSnapshot(
    RobotEmotion Emotion,
    DeviceMode Mode,
    ExpressionChangeMode ChangeMode,
    int IntervalSeconds);

// Menyimpan ekspresi, mode, dan cara pergantian ekspresi selama aplikasi berjalan.
// Dipakai sementara sampai KeychainController selesai; setelah itu perubahan di sini
// cukup diteruskan ke IKeychainController agar perintah benar-benar dikirim ke ESP32.
public class DashboardState
{
    private readonly object _lock = new object();
    private RobotEmotion _currentEmotion = RobotEmotion.Normal;
    private DeviceMode _currentMode = DeviceMode.Face;
    private ExpressionChangeMode _changeMode = ExpressionChangeMode.Manual;
    private int _intervalSeconds = DisplayOptions.DefaultIntervalSeconds;
    private DateTimeOffset _nextRandomChange = DateTimeOffset.MaxValue;

    public DashboardSnapshot GetSnapshot()
    {
        lock (_lock)
        {
            return new DashboardSnapshot(_currentEmotion, _currentMode, _changeMode, _intervalSeconds);
        }
    }

    // Memilih ekspresi sendiri: layar pindah ke mode wajah dan mode acak dihentikan
    public void SetEmotion(RobotEmotion emotion)
    {
        lock (_lock)
        {
            _currentEmotion = emotion;
            _currentMode = DeviceMode.Face;
            _changeMode = ExpressionChangeMode.Manual;
        }
    }

    public void SetMode(DeviceMode mode)
    {
        lock (_lock) _currentMode = mode;
    }

    public void SetChangeMode(ExpressionChangeMode changeMode, int intervalSeconds, DateTimeOffset now)
    {
        lock (_lock)
        {
            _changeMode = changeMode;
            _intervalSeconds = intervalSeconds;
            _nextRandomChange = now.AddSeconds(intervalSeconds);
        }
    }

    // Dipanggil berkala oleh RandomExpressionService.
    // Ekspresi diganti hanya jika mode acak aktif, layar sedang menampilkan wajah,
    // dan jeda waktunya sudah lewat. Ekspresi baru selalu berbeda dari yang sekarang.
    public bool TryApplyRandomExpression(DateTimeOffset now, Random random)
    {
        lock (_lock)
        {
            if (_changeMode != ExpressionChangeMode.Random
                || _currentMode != DeviceMode.Face
                || now < _nextRandomChange)
            {
                return false;
            }

            List<EmotionOption> candidates = DisplayOptions.Emotions
                .Where(e => e.Value != _currentEmotion)
                .ToList();

            _currentEmotion = candidates[random.Next(candidates.Count)].Value;
            _nextRandomChange = now.AddSeconds(_intervalSeconds);
            return true;
        }
    }
}
