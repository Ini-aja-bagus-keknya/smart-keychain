namespace SmartKeychain.Mobile.Channels;

using SmartKeychain.Core.Channels;

// Simulator hardware lokal di aplikasi mobile untuk uji coba tanpa ESP32 fisik.
public sealed class MobileMockCommunicationChannel : BaseCommunicationChannel
{
    public string LastSentPayload { get; private set; } = string.Empty;

    public override Task ConnectAsync(string endpoint)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        ActiveEndpoint = string.IsNullOrWhiteSpace(endpoint) ? "VIRTUAL_EMULATOR" : endpoint.Trim();
        IsConnected = true;
        OnDataReceived("EVT:DEVICE:READY");
        OnDataReceived("EVT:BAT:85");
        return Task.CompletedTask;
    }

    public override Task DisconnectAsync()
    {
        IsConnected = false;
        ActiveEndpoint = string.Empty;
        return Task.CompletedTask;
    }

    public override Task SendRawDataAsync(string data)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        if (!IsConnected)
        {
            throw new InvalidOperationException("Simulator belum diaktifkan.");
        }

        string trimmed = data.Trim();
        LastSentPayload = trimmed.Length > 48 ? trimmed[..48] + "..." : trimmed;
        return Task.CompletedTask;
    }

    public void TriggerVirtualButtonClick()
    {
        if (IsConnected) OnDataReceived("EVT:BTN:CLICK");
    }

    public void TriggerVirtualButtonHold()
    {
        if (IsConnected) OnDataReceived("EVT:BTN:HOLD");
    }

    public void TriggerVirtualTouchPet()
    {
        if (IsConnected) OnDataReceived("EVT:TOUCH:PET");
    }

    public void TriggerVirtualTouchSingleTap()
    {
        if (IsConnected) OnDataReceived("EVT:TOUCH:TAP1");
    }

    public void TriggerVirtualTouchMultiTap()
    {
        if (IsConnected) OnDataReceived("EVT:TOUCH:MULTITAP");
    }

    public void TriggerVirtualTouchRapidTap()
    {
        if (IsConnected) OnDataReceived("EVT:TOUCH:ANGRY");
    }

    public void TriggerVirtualBattery(int percent)
    {
        if (IsConnected) OnDataReceived($"EVT:BAT:{Math.Clamp(percent, -1, 100)}");
    }
}
