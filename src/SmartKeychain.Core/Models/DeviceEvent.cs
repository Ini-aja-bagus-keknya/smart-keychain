namespace SmartKeychain.Core.Models;

/// <summary>
/// Event yang diterima aplikasi dari perangkat ESP32 Smart Keychain.
/// </summary>
public enum DeviceEvent
{
    Unknown = 0,
    ButtonClick,
    ButtonHold,
    DeviceReady,
    TouchPet,
    TouchSingleTap,
    TouchMultiTap,
    TouchRapidTap,
    IdleSleepy,
    BatteryUpdated
}
