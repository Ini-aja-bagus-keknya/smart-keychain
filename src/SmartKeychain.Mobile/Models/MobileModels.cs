namespace SmartKeychain.Mobile.Models;

public enum ExpressionChangeMode
{
    Manual,
    Random
}

public enum ConnectionKind
{
    None,
    Ble,
    Mock
}

public enum OledDitherMode
{
    FloydSteinberg,
    Threshold
}

public record BleDeviceInfo(Guid Id, string Name, int Rssi, bool IsSmartKeychain);
