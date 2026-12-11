using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace PitoRealm.Desktop.Wallpaper;

/// <summary>Receives presentation changes even while Explorer is rebuilding the city strip.</summary>
internal sealed class DesktopSession : IDisposable
{
    private const int PopupWindow = unchecked((int)0x80000000);
    private const int PowerBroadcast = 0x0218;
    private const int SessionChange = 0x02B1;
    private const int PowerSettingChange = 0x8013;
    private const int SessionLock = 7;
    private const int SessionUnlock = 8;
    private static readonly Guid SessionDisplayStatus = new("2B84C20E-AD23-4DDF-93DB-05FFBD7EFCA5");
    private readonly HwndSource messages;
    private readonly IntPtr powerRegistration;
    private readonly bool sessionRegistered;
    private readonly Action<bool> presentationChanged;
    private bool locked;
    private bool displayOn = true;

    public DesktopSession(Action<bool> presentationChanged)
    {
        this.presentationChanged = presentationChanged;
        messages = new HwndSource(new HwndSourceParameters("PitoRealm session events") { WindowStyle = PopupWindow });
        messages.AddHook(OnMessage);
        Guid setting = SessionDisplayStatus;
        powerRegistration = RegisterPowerSettingNotification(messages.Handle, ref setting, 0);
        sessionRegistered = WTSRegisterSessionNotification(messages.Handle, 0);
    }

    public bool CanPresent => !locked && displayOn;

    private IntPtr OnMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        bool wasPresent = CanPresent;
        int reason = unchecked((int)wParam);
        if (message == PowerBroadcast && reason == PowerSettingChange && lParam != IntPtr.Zero &&
            Marshal.PtrToStructure<Guid>(lParam) == SessionDisplayStatus && Marshal.ReadInt32(lParam, 16) >= sizeof(int))
            displayOn = Marshal.ReadInt32(lParam, 20) != 0;
        else if (message == SessionChange && reason is SessionLock or SessionUnlock)
            locked = reason == SessionLock;

        if (wasPresent != CanPresent)
            presentationChanged(CanPresent);
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (sessionRegistered)
            WTSUnRegisterSessionNotification(messages.Handle);
        if (powerRegistration != IntPtr.Zero)
            UnregisterPowerSettingNotification(powerRegistration);
        messages.RemoveHook(OnMessage);
        messages.Dispose();
    }

    [DllImport("user32.dll")]
    private static extern IntPtr RegisterPowerSettingNotification(IntPtr window, ref Guid setting, uint flags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterPowerSettingNotification(IntPtr registration);

    [DllImport("wtsapi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WTSRegisterSessionNotification(IntPtr window, uint flags);

    [DllImport("wtsapi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WTSUnRegisterSessionNotification(IntPtr window);
}
