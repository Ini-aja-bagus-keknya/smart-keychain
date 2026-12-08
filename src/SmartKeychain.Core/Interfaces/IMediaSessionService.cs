namespace SmartKeychain.Core.Interfaces;

using SmartKeychain.Core.Models;

// Kontrak pembaca media yang sedang diputar di PC (Spotify, YouTube, media player).
// Implementasi: WindowsMediaSessionService (asli) dan MockMediaSessionService (simulasi).
public interface IMediaSessionService
{
    // Null jika tidak ada lagu yang sedang diputar
    MediaTrackInfo? CurrentTrack { get; }
    bool IsPlaying { get; }

    // Dipicu saat lagu berganti
    event EventHandler<MediaTrackInfo>? TrackChanged;

    // Dipicu saat posisi lagu berubah (dalam detik)
    event EventHandler<int>? PositionChanged;

    Task StartListeningAsync();
    Task StopListeningAsync();

    // Dipakai saat ESP32 mengirim EVT:BTN:HOLD
    Task TogglePlayPauseAsync();
}
