namespace SmartKeychain.Core.Interfaces;

using SmartKeychain.Core.Models;

// Kontrak pengendali utama gantungan kunci.
// Menerima perintah dari dasbor dan reaksi status PC, lalu meneruskannya ke ESP32 lewat ICommunicationChannel.
public interface IKeychainController
{
    DeviceMode CurrentMode { get; }
    RobotEmotion CurrentEmotion { get; }

    // Mengirim FACE:<EmotionName>
    Task SetEmotionAsync(RobotEmotion emotion);

    // Mengirim MODE:<FACE/CLOCK>
    Task SetModeAsync(DeviceMode mode);
}
