namespace SmartKeychain.Web.Services;

// Layanan latar: tiap detik mengecek apakah sudah waktunya mengganti ekspresi secara acak.
// Berjalan di server, jadi pergantian tetap terjadi walaupun halaman dasbor ditutup.
public class RandomExpressionService : BackgroundService
{
    private readonly DashboardState _state;
    private readonly ILogger<RandomExpressionService> _logger;

    public RandomExpressionService(DashboardState state, ILogger<RandomExpressionService> logger)
    {
        _state = state ?? throw new ArgumentNullException(nameof(state));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            if (_state.TryApplyRandomExpression(DateTimeOffset.UtcNow, Random.Shared))
            {
                _logger.LogDebug("Ekspresi acak diganti menjadi {Emotion}", _state.GetSnapshot().Emotion);
            }
        }
    }
}
