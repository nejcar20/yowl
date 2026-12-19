using System.Runtime.InteropServices;
using Yowl.Core.Triggers;

namespace Yowl.Windows.Platform;

/// <summary>
/// Reports the lid opening and closing through GUID_LIDSWITCH_STATE_CHANGE.
///
/// Registered once at startup and kept for the life of the app, so the lid
/// position is already known when the user arms. Windows sends the current
/// state as soon as the registration is made. A hidden top-level window
/// receives the notifications, on the UI thread.
/// </summary>
internal sealed partial class LidSwitchMonitor : NativeWindow, ILidSwitch, IDisposable
{
    private static readonly Guid LidSwitchStateChange = new("ba3e0f4d-b817-4094-a2d1-d56379e6a0f3");
    private const int WmPowerBroadcast = 0x0218;
    private const int PbtPowerSettingChange = 0x8013;
    private const int DeviceNotifyWindowHandle = 0;

    private IntPtr _registration;
    private Action<bool>? _onChange;

    public LidSwitchMonitor(bool lidPresent)
    {
        if (!lidPresent) return;
        CreateHandle(new CreateParams());
        var setting = LidSwitchStateChange;
        _registration = RegisterPowerSettingNotification(Handle, ref setting, DeviceNotifyWindowHandle);
        IsAvailable = _registration != IntPtr.Zero;
    }

    public bool IsAvailable { get; }
    public bool? IsOpen { get; private set; }

    public void Start(Action<bool> onChange) => _onChange = onChange;
    public void Stop() => _onChange = null;

    /// <summary>For the self-test.</summary>
    public string Describe() =>
        !IsAvailable ? "no lid reported" : IsOpen switch { true => "open", false => "closed", null => "not reported yet" };

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmPowerBroadcast && (int)m.WParam == PbtPowerSettingChange && m.LParam != IntPtr.Zero)
        {
            // POWERBROADCAST_SETTING: a GUID, a DWORD data length, then the data.
            var setting = Marshal.PtrToStructure<Guid>(m.LParam);
            if (setting == LidSwitchStateChange && Marshal.ReadInt32(m.LParam, 16) >= 4)
            {
                var open = Marshal.ReadInt32(m.LParam, 20) != 0;
                IsOpen = open;
                _onChange?.Invoke(open);
            }
            m.Result = 1;
            return;
        }
        base.WndProc(ref m);
    }

    public void Dispose()
    {
        if (_registration != IntPtr.Zero) UnregisterPowerSettingNotification(_registration);
        _registration = IntPtr.Zero;
        if (Handle != IntPtr.Zero) DestroyHandle();
    }

    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial IntPtr RegisterPowerSettingNotification(IntPtr recipient, ref Guid powerSettingGuid, int flags);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool UnregisterPowerSettingNotification(IntPtr handle);
}
