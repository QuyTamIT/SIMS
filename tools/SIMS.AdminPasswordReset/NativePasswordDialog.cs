using System.Runtime.InteropServices;
using System.Text;

namespace SIMS.AdminPasswordReset;

internal static class NativePasswordDialog
{
    private const uint WS_POPUP = 0x80000000;
    private const uint WS_CAPTION = 0x00C00000;
    private const uint WS_SYSMENU = 0x00080000;
    private const uint WS_VISIBLE = 0x10000000;
    private const uint WS_CHILD = 0x40000000;
    private const uint WS_BORDER = 0x00800000;
    private const uint WS_TABSTOP = 0x00010000;
    private const uint ES_PASSWORD = 0x0020;
    private const uint ES_AUTOHSCROLL = 0x0080;
    private const uint BS_DEFPUSHBUTTON = 0x0001;

    private const int WM_COMMAND = 0x0111;
    private const int WM_CLOSE = 0x0010;
    private const int WM_DESTROY = 0x0002;
    private const int WM_SETFONT = 0x0030;
    private const int DEFAULT_GUI_FONT = 17;
    private const int SW_SHOW = 5;

    private const int IDOK = 1;
    private const int IDCANCEL = 2;
    private const int ID_EDIT = 100;

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern ushort RegisterClassExW(ref WNDCLASSEX lpwcx);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateWindowExW(
        uint dwExStyle, string lpClassName, string lpWindowName, uint dwStyle,
        int x, int y, int nWidth, int nHeight, IntPtr hWndParent, IntPtr hMenu, IntPtr hInstance, IntPtr lpParam);

    [DllImport("user32.dll")]
    private static extern bool DestroyWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool UpdateWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int GetMessageW(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);

    [DllImport("user32.dll")]
    private static extern bool TranslateMessage(ref MSG lpMsg);

    [DllImport("user32.dll")]
    private static extern IntPtr DispatchMessageW(ref MSG lpMsg);

    [DllImport("user32.dll")]
    private static extern bool IsDialogMessageW(IntPtr hDlg, ref MSG lpMsg);

    [DllImport("user32.dll")]
    private static extern void PostQuitMessage(int nExitCode);

    [DllImport("user32.dll")]
    private static extern IntPtr DefWindowProcW(IntPtr hWnd, uint uMsg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextW(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern IntPtr SetFocus(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessageW(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

    [DllImport("gdi32.dll")]
    private static extern IntPtr GetStockObject(int fnObject);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandleW(string? lpModuleName);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WNDCLASSEX
    {
        public uint cbSize;
        public uint style;
        public WndProc lpfnWndProc;
        public int cbClsExtra;
        public int cbWndExtra;
        public IntPtr hInstance;
        public IntPtr hIcon;
        public IntPtr hCursor;
        public IntPtr hbrBackground;
        public string? lpszMenuName;
        public string lpszClassName;
        public IntPtr hIconSm;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSG
    {
        public IntPtr hwnd;
        public uint message;
        public IntPtr wParam;
        public IntPtr lParam;
        public uint time;
        public int pt_x;
        public int pt_y;
    }

    private delegate IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    private static WndProc? _wndProcDelegate;
    private static IntPtr _hEdit;
    private static string? _resultPassword;
    private static bool _cancelled;

    internal static string Read(int maximumLength, string promptTitle = "SIMS — Hộp thoại Mật khẩu An toàn (Development)", string promptMessage = "Nhập mật khẩu (hỗ trợ đầy đủ bộ gõ tiếng Việt VIE/VNI và dán clipboard):")
    {
        _resultPassword = null;
        _cancelled = false;
        var className = "SIMSPwdDlg_" + Guid.NewGuid().ToString("N");
        var hInst = GetModuleHandleW(null);

        _wndProcDelegate = (hWnd, msg, wParam, lParam) =>
        {
            if (msg == WM_COMMAND)
            {
                var id = (int)(wParam.ToInt64() & 0xFFFF);
                if (id == IDOK)
                {
                    var sb = new StringBuilder(maximumLength + 2);
                    GetWindowTextW(_hEdit, sb, maximumLength + 2);
                    _resultPassword = sb.ToString();
                    DestroyWindow(hWnd);
                    return IntPtr.Zero;
                }
                if (id == IDCANCEL)
                {
                    _cancelled = true;
                    DestroyWindow(hWnd);
                    return IntPtr.Zero;
                }
            }
            if (msg == WM_CLOSE)
            {
                _cancelled = true;
                DestroyWindow(hWnd);
                return IntPtr.Zero;
            }
            if (msg == WM_DESTROY)
            {
                PostQuitMessage(0);
                return IntPtr.Zero;
            }
            return DefWindowProcW(hWnd, msg, wParam, lParam);
        };

        var wcx = new WNDCLASSEX
        {
            cbSize = (uint)Marshal.SizeOf<WNDCLASSEX>(),
            style = 0x0008, // CS_DBLCLKS
            lpfnWndProc = _wndProcDelegate,
            hInstance = hInst,
            hbrBackground = (IntPtr)(6), // COLOR_WINDOW
            lpszClassName = className
        };

        RegisterClassExW(ref wcx);

        var screenW = GetSystemMetrics(0); // SM_CXSCREEN
        var screenH = GetSystemMetrics(1); // SM_CYSCREEN
        var dlgW = 460;
        var dlgH = 190;
        var dlgX = Math.Max(0, (screenW - dlgW) / 2);
        var dlgY = Math.Max(0, (screenH - dlgH) / 2);

        var hWnd = CreateWindowExW(
            0x00000008, // WS_EX_TOPMOST
            className, promptTitle,
            WS_POPUP | WS_CAPTION | WS_SYSMENU | WS_VISIBLE,
            dlgX, dlgY, dlgW, dlgH,
            IntPtr.Zero, IntPtr.Zero, hInst, IntPtr.Zero);

        var font = GetStockObject(DEFAULT_GUI_FONT);

        // Prompt text
        var hLabel = CreateWindowExW(
            0, "STATIC", promptMessage,
            WS_CHILD | WS_VISIBLE,
            24, 18, 400, 20,
            hWnd, IntPtr.Zero, hInst, IntPtr.Zero);
        SendMessageW(hLabel, WM_SETFONT, font, (IntPtr)1);

        // Edit Control with ES_PASSWORD (bullet dots ●●●, full native IME / TSF support)
        _hEdit = CreateWindowExW(
            0x00000200, // WS_EX_CLIENTEDGE
            "EDIT", "",
            WS_CHILD | WS_VISIBLE | WS_BORDER | ES_PASSWORD | ES_AUTOHSCROLL | WS_TABSTOP,
            24, 46, 400, 28,
            hWnd, (IntPtr)ID_EDIT, hInst, IntPtr.Zero);
        SendMessageW(_hEdit, WM_SETFONT, font, (IntPtr)1);

        // OK Button (Default button for Enter key)
        var hBtnOk = CreateWindowExW(
            0, "BUTTON", "Xác nhận (Enter)",
            WS_CHILD | WS_VISIBLE | BS_DEFPUSHBUTTON | WS_TABSTOP,
            180, 95, 120, 32,
            hWnd, (IntPtr)IDOK, hInst, IntPtr.Zero);
        SendMessageW(hBtnOk, WM_SETFONT, font, (IntPtr)1);

        // Cancel Button (for Esc key)
        var hBtnCancel = CreateWindowExW(
            0, "BUTTON", "Hủy (Esc)",
            WS_CHILD | WS_VISIBLE | WS_TABSTOP,
            314, 95, 110, 32,
            hWnd, (IntPtr)IDCANCEL, hInst, IntPtr.Zero);
        SendMessageW(hBtnCancel, WM_SETFONT, font, (IntPtr)1);

        ShowWindow(hWnd, SW_SHOW);
        UpdateWindow(hWnd);
        SetForegroundWindow(hWnd);
        SetFocus(_hEdit);

        while (GetMessageW(out var msg, IntPtr.Zero, 0, 0) > 0)
        {
            if (!IsDialogMessageW(hWnd, ref msg))
            {
                TranslateMessage(ref msg);
                DispatchMessageW(ref msg);
            }
        }

        if (_cancelled || _resultPassword is null)
            throw new OperationCanceledException("Người dùng đã hủy nhập mật khẩu.");

        if (_resultPassword.Length > maximumLength)
            throw new ResetRefused($"Mật khẩu tối đa {maximumLength} ký tự; chưa ghi dữ liệu.");

        return _resultPassword;
    }
}

