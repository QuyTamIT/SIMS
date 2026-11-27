using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace SIMS.AdminPasswordReset;

internal enum InputPromptMode
{
    Auto,
    DialogOnly,
    TerminalOnly
}

internal static class HiddenPassword
{
    private const int STD_INPUT_HANDLE = -10;
    private const uint ENABLE_ECHO_INPUT = 0x0004;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GetStdHandle(int nStdHandle);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetConsoleMode(IntPtr hConsoleHandle, out uint lpMode);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetConsoleMode(IntPtr hConsoleHandle, uint dwMode);

    internal static string Read(
        int maximumLength,
        InputPromptMode promptMode = InputPromptMode.Auto,
        TextWriter? output = null,
        Func<string>? dialogReader = null,
        Func<string>? consoleReader = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumLength);
        output ??= Console.Out;

        if (promptMode == InputPromptMode.DialogOnly)
        {
            output.WriteLine("Đang mở Hộp thoại Windows an toàn...");
            return (dialogReader ?? (() => NativePasswordDialog.Read(maximumLength)))();
        }

        if (promptMode == InputPromptMode.TerminalOnly)
        {
            return (consoleReader ?? (() => ReadFromConsole(maximumLength, output)))();
        }

        // Auto mode: Prompt user to choose between Native Dialog and Terminal
        output.WriteLine("Phương thức nhập mật khẩu an toàn:");
        output.WriteLine(" [1] Hộp thoại Windows an toàn (Hỗ trợ 100% bộ gõ VIE / VNI, Paste) [Mặc định - Nhấn Enter]");
        output.WriteLine(" [2] Nhập trực tiếp trong Terminal (Ẩn ký tự)");
        output.Write("Lựa chọn [1]: ");
        var choice = Console.ReadLine()?.Trim();
        if (string.Equals(choice, "2", StringComparison.Ordinal))
        {
            return (consoleReader ?? (() => ReadFromConsole(maximumLength, output)))();
        }

        output.WriteLine("Đang mở Hộp thoại Windows an toàn...");
        return (dialogReader ?? (() => NativePasswordDialog.Read(maximumLength)))();
    }

    internal static string ReadFromConsole(int maximumLength, TextWriter? output = null)
    {
        output ??= Console.Out;
        output.Write("Nhập mật khẩu (ẩn, nhấn Enter khi hoàn tất): ");

        var hStdin = GetStdHandle(STD_INPUT_HANDLE);
        var modeChanged = false;
        uint originalMode = 0;

        if (GetConsoleMode(hStdin, out originalMode))
        {
            modeChanged = SetConsoleMode(hStdin, originalMode & ~ENABLE_ECHO_INPUT);
        }

        try
        {
            var line = Console.ReadLine() ?? string.Empty;
            output.WriteLine();
            line = line.TrimEnd('\r', '\n');

            if (line.Length > maximumLength)
                throw new ResetRefused($"Mật khẩu tối đa {maximumLength} ký tự; chưa ghi dữ liệu.");

            return line;
        }
        finally
        {
            if (modeChanged)
            {
                SetConsoleMode(hStdin, originalMode);
            }
        }
    }

    internal static string ReadFromKeyEvents(
        int maximumLength,
        Func<ConsoleKeyInfo> readKey,
        TextWriter? output = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumLength);
        output ??= Console.Out;
        var buffer = new char[maximumLength];
        var length = 0;
        try
        {
            while (true)
            {
                var key = readKey();
                if (key.Key == ConsoleKey.Escape ||
                    (key.Key == ConsoleKey.C && key.Modifiers.HasFlag(ConsoleModifiers.Control)))
                    throw new OperationCanceledException();
                if (key.Key == ConsoleKey.Enter || key.KeyChar == '\r' || key.KeyChar == '\n')
                {
                    output.WriteLine();
                    return new string(buffer, 0, length);
                }
                if (key.Key == ConsoleKey.Backspace || key.KeyChar == '\b' || key.KeyChar == '\x7f')
                {
                    if (length > 0) buffer[--length] = '\0';
                    continue;
                }
                if (char.IsControl(key.KeyChar)) continue;
                if (length == maximumLength)
                    throw new ResetRefused($"Mật khẩu tối đa {maximumLength} ký tự; chưa ghi dữ liệu.");
                buffer[length++] = key.KeyChar;
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(MemoryMarshal.AsBytes(buffer.AsSpan()));
        }
    }
}
