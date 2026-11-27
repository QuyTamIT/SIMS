using Microsoft.AspNetCore.Identity;
using SIMS.Persistence.Identity;

namespace SIMS.AdminPasswordReset;

internal static class HiddenPasswordTests
{
    internal static int Run()
    {
        Console.WriteLine("=== CHẠY KIỂM THỬ ĐỘC LẬP (IN-MEMORY / OFFLINE) ===");
        Console.WriteLine("Không kết nối SQL Server, không chạm dữ liệu SIMSDb thật.\n");

        var passed = 0;
        var failed = 0;

        void Assert(bool condition, string testName)
        {
            if (condition)
            {
                Console.WriteLine($"[PASS] {testName}");
                passed++;
            }
            else
            {
                Console.Error.WriteLine($"[FAIL] {testName}");
                failed++;
            }
        }

        // Test 1: Standard ASCII / English keyboard input
        {
            var keys = new[]
            {
                new ConsoleKeyInfo('a', ConsoleKey.A, false, false, false),
                new ConsoleKeyInfo('b', ConsoleKey.B, false, false, false),
                new ConsoleKeyInfo('c', ConsoleKey.C, false, false, false),
                new ConsoleKeyInfo('1', ConsoleKey.D1, false, false, false),
                new ConsoleKeyInfo('2', ConsoleKey.D2, false, false, false),
                new ConsoleKeyInfo('3', ConsoleKey.D3, false, false, false),
                new ConsoleKeyInfo('\r', ConsoleKey.Enter, false, false, false),
            };
            var index = 0;
            var result = HiddenPassword.ReadFromKeyEvents(100, () => keys[index++], TextWriter.Null);
            Assert(result == "abc123", "Nhập ký tự ASCII chuẩn (EN) qua KeyEvents");
        }

        // Test 2: Vietnamese IME (VIE) characters
        {
            var keys = new[]
            {
                new ConsoleKeyInfo('M', ConsoleKey.M, false, false, false),
                new ConsoleKeyInfo('ậ', ConsoleKey.NoName, false, false, false),
                new ConsoleKeyInfo('t', ConsoleKey.T, false, false, false),
                new ConsoleKeyInfo('K', ConsoleKey.K, false, false, false),
                new ConsoleKeyInfo('h', ConsoleKey.H, false, false, false),
                new ConsoleKeyInfo('ẩ', ConsoleKey.NoName, false, false, false),
                new ConsoleKeyInfo('u', ConsoleKey.U, false, false, false),
                new ConsoleKeyInfo('@', ConsoleKey.D2, false, false, true),
                new ConsoleKeyInfo('1', ConsoleKey.D1, false, false, false),
                new ConsoleKeyInfo('\r', ConsoleKey.Enter, false, false, false),
            };
            var index = 0;
            var result = HiddenPassword.ReadFromKeyEvents(100, () => keys[index++], TextWriter.Null);
            Assert(result == "MậtKhẩu@1", "Nhập ký tự tiếng Việt có dấu (VIE Unicode) qua KeyEvents");
        }

        // Test 3: Backspace key editing & backspace on empty buffer
        {
            var keys = new[]
            {
                new ConsoleKeyInfo('\b', ConsoleKey.Backspace, false, false, false), // Empty backspace
                new ConsoleKeyInfo('a', ConsoleKey.A, false, false, false),
                new ConsoleKeyInfo('b', ConsoleKey.B, false, false, false),
                new ConsoleKeyInfo('x', ConsoleKey.X, false, false, false), // Typo
                new ConsoleKeyInfo('\b', ConsoleKey.Backspace, false, false, false), // Delete 'x'
                new ConsoleKeyInfo('c', ConsoleKey.C, false, false, false),
                new ConsoleKeyInfo('1', ConsoleKey.D1, false, false, false),
                new ConsoleKeyInfo('\r', ConsoleKey.Enter, false, false, false),
            };
            var index = 0;
            var result = HiddenPassword.ReadFromKeyEvents(100, () => keys[index++], TextWriter.Null);
            Assert(result == "abc1", "Xử lý phím Backspace xóa ký tự lỗi và trên buffer rỗng");
        }

        // Test 4: Paste simulation (multiple characters in sequence terminated by \n or \r)
        {
            var pasted = "P@ssw0rdPaste!";
            var keyList = new List<ConsoleKeyInfo>();
            foreach (var ch in pasted)
                keyList.Add(new ConsoleKeyInfo(ch, ConsoleKey.NoName, false, false, false));
            keyList.Add(new ConsoleKeyInfo('\n', ConsoleKey.Enter, false, false, false));

            var index = 0;
            var result = HiddenPassword.ReadFromKeyEvents(100, () => keyList[index++], TextWriter.Null);
            Assert(result == pasted, "Xử lý dán chuỗi ký tự (Paste clipboard) và kết thúc Enter");
        }

        // Test 5: Ignored control / arrow keys
        {
            var keys = new[]
            {
                new ConsoleKeyInfo('\0', ConsoleKey.UpArrow, false, false, false), // Arrow key
                new ConsoleKeyInfo('a', ConsoleKey.A, false, false, false),
                new ConsoleKeyInfo('\0', ConsoleKey.F1, false, false, false), // F1 key
                new ConsoleKeyInfo('b', ConsoleKey.B, false, false, false),
                new ConsoleKeyInfo('\0', ConsoleKey.Escape, false, false, false), // Handled or ignored
                new ConsoleKeyInfo('c', ConsoleKey.C, false, false, false),
                new ConsoleKeyInfo('\r', ConsoleKey.Enter, false, false, false),
            };
            // Note: Escape key would cancel unless handled; here let's test arrow keys & function keys
            var arrowKeys = new[]
            {
                new ConsoleKeyInfo('\0', ConsoleKey.UpArrow, false, false, false),
                new ConsoleKeyInfo('x', ConsoleKey.X, false, false, false),
                new ConsoleKeyInfo('\0', ConsoleKey.DownArrow, false, false, false),
                new ConsoleKeyInfo('y', ConsoleKey.Y, false, false, false),
                new ConsoleKeyInfo('\0', ConsoleKey.RightArrow, false, false, false),
                new ConsoleKeyInfo('\r', ConsoleKey.Enter, false, false, false),
            };
            var index = 0;
            var result = HiddenPassword.ReadFromKeyEvents(100, () => arrowKeys[index++], TextWriter.Null);
            Assert(result == "xy", "Bỏ qua phím mũi tên và control key không in được");
        }

        // Test 6: IPasswordHasher<AppUser>.VerifyHashedPassword (In-memory pure verification)
        {
            var hasher = new PasswordHasher<AppUser>();
            var dummyUser = new AppUser { Id = "test-id", UserName = "test@sims.com", FirstName = "Test", LastName = "User" };
            var rawPassword = "SamplePassword123!";
            var hash = hasher.HashPassword(dummyUser, rawPassword);

            var matchResult = hasher.VerifyHashedPassword(dummyUser, hash, rawPassword);
            var mismatchResult = hasher.VerifyHashedPassword(dummyUser, hash, "WrongPassword");

            Assert(matchResult != PasswordVerificationResult.Failed, "IPasswordHasher.VerifyHashedPassword: Trả về thành công với mật khẩu đúng");
            Assert(mismatchResult == PasswordVerificationResult.Failed, "IPasswordHasher.VerifyHashedPassword: Trả về Failed với mật khẩu sai");
        }

        Console.WriteLine($"\nTổng kết kiểm thử: {passed} đạt, {failed} thất bại.");
        return failed == 0 ? 0 : 1;
    }
}
