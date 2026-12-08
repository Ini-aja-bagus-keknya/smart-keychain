namespace SmartKeychain.Core.Interfaces;

using SmartKeychain.Core.Models;

// Kontrak pengendali utama gantungan kunci.
// Menghubungkan IMediaSessionService (sumber lagu) dengan ICommunicationChannel (ESP32).
public interface IKeychainController
{
    DeviceMode CurrentMode { get; }
    RobotEmotion CurrentEmotion { get; }

    // Mengirim MEDIA:<Artist>|<Title>|<DurationSec>|<PositionSec>|<State>
    Task SendMediaUpdateAsync(MediaTrackInfo track);

    // Mengirim FACE:<EmotionName>
    Task SetEmotionAsync(RobotEmotion emotion);

    // Mengirim MODE:<FACE/MUSIC/CLOCK>
    Task SetModeAsync(DeviceMode mode);
}
