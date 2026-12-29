namespace SmartKeychain.Core.Interfaces;

using SmartKeychain.Core.Models;

// Kontrak pengendali utama gantungan kunci.
// Menerima perintah dari dasbor dan reaksi status PC, lalu meneruskannya ke ESP32 lewat ICommunicationChannel.
public interface IKeychainController
{
    DeviceMode CurrentMode { get; }
    RobotEmotion CurrentEmotion { get; }
    bool IsTouchEnabled { get; }
    bool IsAnimationPlaying { get; }
    int? BatteryPercentage { get; }

    // Mengirim FACE:<EmotionName>
    Task SetEmotionAsync(RobotEmotion emotion);

    // Mengirim MODE:<FACE/CLOCK/IMAGE>
    Task SetModeAsync(DeviceMode mode);

    // Mengirim TOUCH:<ON/OFF>
    Task SetTouchEnabledAsync(bool enabled);

    // Mengirim ANIM:<PLAY/PAUSE>
    Task SetAnimationPlayingAsync(bool playing);

    // Mengirim gambar 128x64 (1024 byte, 1-bit MSB-first) lalu beralih ke MODE:IMAGE
    Task SendImageAsync(byte[] bitmap1024);
}
