using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;

namespace MarketPulse.Helpers;

/// <summary>Win32 system tray icon using Shell_NotifyIcon P/Invoke.</summary>
public sealed class TrayHelper : IDisposable
{
    // ─── Win32 constants ───────────────────────────────────────────────────────
    private const uint NIM_ADD    = 0;
    private const uint NIM_MODIFY = 1;
    private const uint NIM_DELETE = 2;
    private const uint NIF_MESSAGE= 0x01;
    private const uint NIF_ICON   = 0x02;
    private const uint NIF_TIP    = 0x04;
    private const int  WM_USER    = 0x0400;
    private const int  WM_TRAY    = WM_USER + 100;
    private const int  WM_LBUTTONDBLCLK = 0x0203;
    private const int  WM_RBUTTONUP     = 0x0205;
    private const int  WM_DESTROY       = 0x0002;
    private const int  WS_OVERLAPPEDWINDOW = 0x00CF0000;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NOTIFYICONDATA
    {
        public int  cbSize;
        public nint hWnd;
        public uint uID;
        public uint uFlags;
        public uint uCallbackMessage;
        public nint hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szTip;
        public uint dwState;
        public uint dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string szInfo;
        public uint uTimeout;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string szInfoTitle;
        public uint dwInfoFlags;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern bool Shell_NotifyIcon(uint dwMessage, ref NOTIFYICONDATA lpdata);

    [DllImport("user32.dll")]
    private static extern nint LoadIcon(nint hInstance, nint lpIconName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint CreateWindowEx(uint exStyle, string lpClassName, string lpWindowName,
        uint dwStyle, int x, int y, int w, int h, nint hWndParent, nint hMenu, nint hInstance, nint lpParam);

    [DllImport("user32.dll")]
    private static extern bool DestroyWindow(nint hWnd);

    [DllImport("user32.dll")]
    private static extern nint DefWindowProc(nint hWnd, uint msg, nint wParam, nint lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool RegisterClass(ref WNDCLASS lpWndClass);

    [DllImport("user32.dll")]
    private static extern bool GetMessage(out MSG lpMsg, nint hWnd, uint min, uint max);

    [DllImport("user32.dll")]
    private static extern bool TranslateMessage(ref MSG lpMsg);

    [DllImport("user32.dll")]
    private static extern nint DispatchMessage(ref MSG lpMsg);

    [DllImport("kernel32.dll")]
    private static extern nint GetModuleHandle(string? lpModuleName);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WNDCLASS
    {
        public uint style;
        public nint lpfnWndProc;
        public int  cbClsExtra;
        public int  cbWndExtra;
        public nint hInstance;
        public nint hIcon;
        public nint hCursor;
        public nint hbrBackground;
        public string? lpszMenuName;
        public string  lpszClassName;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSG
    {
        public nint hwnd;
        public uint message;
        public nint wParam;
        public nint lParam;
        public uint time;
        public int  ptX;
        public int  ptY;
    }

    private delegate nint WndProcDelegate(nint hWnd, uint msg, nint wParam, nint lParam);

    // ─── Instance state ────────────────────────────────────────────────────────
    private nint _msgWnd;
    private NOTIFYICONDATA _nid;
    private readonly WndProcDelegate _wndProc;
    private Action? _onDoubleClick;
    private bool _disposed;

    public TrayHelper(Action onDoubleClick)
    {
        _onDoubleClick = onDoubleClick;
        _wndProc       = WndProc;

        var hInst     = GetModuleHandle(null);
        var className = "MarketPulseTray";

        var wc = new WNDCLASS
        {
            lpfnWndProc  = Marshal.GetFunctionPointerForDelegate(_wndProc),
            hInstance    = hInst,
            lpszClassName= className,
        };
        RegisterClass(ref wc);

        _msgWnd = CreateWindowEx(0, className, "", 0, 0, 0, 0, 0,
            new nint(-3) /* HWND_MESSAGE */, nint.Zero, hInst, nint.Zero);

        _nid = new NOTIFYICONDATA
        {
            cbSize           = Marshal.SizeOf<NOTIFYICONDATA>(),
            hWnd             = _msgWnd,
            uID              = 1,
            uFlags           = NIF_MESSAGE | NIF_ICON | NIF_TIP,
            uCallbackMessage = (uint)WM_TRAY,
            hIcon            = LoadIcon(nint.Zero, new nint(32512)), // IDI_APPLICATION
            szTip            = "MarketPulse",
        };
        Shell_NotifyIcon(NIM_ADD, ref _nid);
    }

    private nint WndProc(nint hWnd, uint msg, nint wParam, nint lParam)
    {
        if (msg == WM_TRAY)
        {
            var evt = (int)(lParam & 0xFFFF);
            if (evt == WM_LBUTTONDBLCLK)
                _onDoubleClick?.Invoke();
        }
        return DefWindowProc(hWnd, msg, wParam, lParam);
    }

    public void UpdateTooltip(string tip)
    {
        _nid.szTip = tip.Length > 127 ? tip[..127] : tip;
        Shell_NotifyIcon(NIM_MODIFY, ref _nid);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Shell_NotifyIcon(NIM_DELETE, ref _nid);
        if (_msgWnd != nint.Zero) DestroyWindow(_msgWnd);
        _msgWnd = nint.Zero;
    }
}
