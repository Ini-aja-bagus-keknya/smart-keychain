namespace SmartKeychain.Core.Interfaces;

using SmartKeychain.Core.Models;

/// <summary>
/// Kontrak controller utama untuk mengatur mode, emosi, dan pembaruan media ke Smart Keychain.
/// </summary>
public interface IKeychainController
{
    DeviceMode CurrentMode { get; }

    Task SendMediaUpdateAsync(MediaTrackInfo track);
    Task SetEmotionAsync(RobotEmotion emotion);
    Task SetModeAsync(DeviceMode mode);
}
