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
    private const int  WM_COMMAND       = 0x0111;
    private const int  WM_NULL          = 0x0000;
    private const int  WS_OVERLAPPEDWINDOW = 0x00CF0000;

    private const uint MF_STRING    = 0x0000;
    private const uint TPM_RIGHTBUTTON  = 0x0002;
    private const uint TPM_BOTTOMALIGN  = 0x0020;
    private const uint IMAGE_ICON       = 1;
    private const uint LR_LOADFROMFILE  = 0x0010;

    private const int ID_TRAY_OPEN = 1001;
    private const int ID_TRAY_EXIT = 1002;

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
    private static extern nint LoadImage(nint hinst, string lpszName, uint uType, int cxDesired, int cyDesired, uint fuLoad);

    [DllImport("user32.dll")]
    private static extern nint CreatePopupMenu();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool AppendMenu(nint hMenu, uint uFlags, nuint uIDNewItem, string lpNewItem);

    [DllImport("user32.dll")]
    private static extern bool DestroyMenu(nint hMenu);

    [DllImport("user32.dll")]
    private static extern bool TrackPopupMenuEx(nint hMenu, uint uFlags, int x, int y, nint hWnd, nint lptpm);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(nint hWnd);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(nint hWnd, uint msg, nint wParam, nint lParam);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT lpPoint);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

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
    private Action? _onOpen;
    private Action? _onExit;
    private bool _disposed;

    public TrayHelper(Action onOpen, Action onExit)
    {
        _onOpen  = onOpen;
        _onExit  = onExit;
        _wndProc = WndProc;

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
            hIcon            = LoadAppIcon(),
            szTip            = "MarketPulse",
        };
        Shell_NotifyIcon(NIM_ADD, ref _nid);
    }

    private static nint LoadAppIcon()
    {
        var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico");
        if (File.Exists(iconPath))
        {
            var hIcon = LoadImage(nint.Zero, iconPath, IMAGE_ICON, 16, 16, LR_LOADFROMFILE);
            if (hIcon != nint.Zero)
                return hIcon;
        }
        return LoadIcon(nint.Zero, new nint(32512)); // fallback: IDI_APPLICATION
    }

    private nint WndProc(nint hWnd, uint msg, nint wParam, nint lParam)
    {
        if (msg == WM_TRAY)
        {
            var evt = (int)(lParam & 0xFFFF);
            if (evt == WM_LBUTTONDBLCLK)
                _onOpen?.Invoke();
            else if (evt == WM_RBUTTONUP)
                ShowContextMenu();
        }
        else if (msg == WM_COMMAND)
        {
            var id = (int)(wParam & 0xFFFF);
            if (id == ID_TRAY_OPEN)
                _onOpen?.Invoke();
            else if (id == ID_TRAY_EXIT)
                _onExit?.Invoke();
        }
        return DefWindowProc(hWnd, msg, wParam, lParam);
    }

    private void ShowContextMenu()
    {
        GetCursorPos(out var pt);
        var hMenu = CreatePopupMenu();
        AppendMenu(hMenu, MF_STRING, ID_TRAY_OPEN, "Open MarketPulse");
        AppendMenu(hMenu, MF_STRING, ID_TRAY_EXIT, "Exit");

        // Required so the popup dismisses correctly when it loses focus (classic Win32 tray-menu quirk).
        SetForegroundWindow(_msgWnd);
        TrackPopupMenuEx(hMenu, TPM_RIGHTBUTTON | TPM_BOTTOMALIGN, pt.X, pt.Y, _msgWnd, nint.Zero);
        PostMessage(_msgWnd, WM_NULL, nint.Zero, nint.Zero);

        DestroyMenu(hMenu);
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
