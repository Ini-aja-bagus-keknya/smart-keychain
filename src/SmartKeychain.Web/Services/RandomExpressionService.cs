namespace SmartKeychain.Web.Services;

// Layanan latar: tiap detik mengecek apakah sudah waktunya mengganti ekspresi secara acak.
// Berjalan di server, jadi pergantian tetap terjadi walaupun halaman dasbor ditutup.
public class RandomExpressionService : BackgroundService
{
    private readonly DashboardState _state;
    private readonly DeviceConnection _device;
    private readonly ILogger<RandomExpressionService> _logger;

    public RandomExpressionService(DashboardState state, DeviceConnection device, ILogger<RandomExpressionService> logger)
    {
        _state = state ?? throw new ArgumentNullException(nameof(state));
        _device = device ?? throw new ArgumentNullException(nameof(device));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            if (_state.TryApplyRandomExpression(DateTimeOffset.UtcNow, Random.Shared))
            {
                DashboardSnapshot snapshot = _state.GetSnapshot();
                _logger.LogDebug("Ekspresi acak diganti menjadi {Emotion}", snapshot.Emotion);

                string? error = await _device.ApplyAsync(snapshot);
                if (error is not null)
                {
                    _logger.LogWarning("Ekspresi acak tidak terkirim ke ESP32: {Error}", error);
                }
            }
        }
    }
}
