using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace DigiFlowErp.Win32
{
    public class ControlSnapshot
    {
        public IntPtr Hwnd { get; set; }
        public IntPtr ParentHwnd { get; set; }
        public string ClassName { get; set; }
        public string Text { get; set; }
        public int RelX { get; set; }
        public int RelY { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }

        public ControlSnapshot() { }

        public ControlSnapshot(long hwnd, long parentHwnd, string cls, string text, int rx, int ry, int w, int h)
        {
            Hwnd = new IntPtr(hwnd);
            ParentHwnd = new IntPtr(parentHwnd);
            ClassName = cls ?? "";
            Text = text ?? "";
            RelX = rx;
            RelY = ry;
            Width = w;
            Height = h;
        }
    }

    public static class ErpWin32Driver
    {
        public static string GetClass(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero) return "";
            var sb = new StringBuilder(256);
            NativeWin32.GetClassName(hWnd, sb, 256);
            return sb.ToString();
        }

        public static string SafeGetText(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero) return "";
            var sb = new StringBuilder(512);
            for (int attempt = 0; attempt < 3; attempt++)
            {
                sb.Clear();
                IntPtr res;
                IntPtr ok = NativeWin32.SendMessageTimeout(hWnd, NativeWin32.WM_GETTEXT, new IntPtr(512), sb, NativeWin32.SMTO_ABORTIFHUNG, 650, out res);
                if (ok != IntPtr.Zero)
                {
                    return sb.ToString();
                }
                Thread.Sleep(35);
            }
            sb.Clear();
            NativeWin32.GetWindowText(hWnd, sb, 512);
            return sb.ToString();
        }

        public static IntPtr FindVisibleTopWindow(string className, string titleContains = null)
        {
            IntPtr found = IntPtr.Zero;
            NativeWin32.EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                if (!NativeWin32.IsWindowVisible(hWnd)) return true;
                string cls = GetClass(hWnd);
                if (!string.Equals(cls, className, StringComparison.OrdinalIgnoreCase)) return true;
                if (!string.IsNullOrEmpty(titleContains))
                {
                    string title = SafeGetText(hWnd);
                    if (title.IndexOf(titleContains, StringComparison.OrdinalIgnoreCase) < 0) return true;
                }
                found = hWnd;
                return false;
            }, IntPtr.Zero);
            return found;
        }

        public static List<IntPtr> FindProcessVisibleTopWindows(uint processId, string className)
        {
            var list = new List<IntPtr>();
            NativeWin32.EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                if (!NativeWin32.IsWindowVisible(hWnd)) return true;
                uint pid;
                NativeWin32.GetWindowThreadProcessId(hWnd, out pid);
                if (pid != processId) return true;
                if (!string.IsNullOrEmpty(className))
                {
                    string cls = GetClass(hWnd);
                    if (!string.Equals(cls, className, StringComparison.OrdinalIgnoreCase)) return true;
                }
                list.Add(hWnd);
                return true;
            }, IntPtr.Zero);
            return list;
        }

        public static List<ControlSnapshot> SnapshotVisibleChildren(IntPtr topHwnd)
        {
            var list = new List<ControlSnapshot>();
            if (topHwnd == IntPtr.Zero) return list;

            NativeWin32.RECT winRect;
            NativeWin32.GetWindowRect(topHwnd, out winRect);

            NativeWin32.EnumChildWindows(topHwnd, delegate(IntPtr ch, IntPtr lParam)
            {
                if (!NativeWin32.IsWindowVisible(ch)) return true;
                NativeWin32.RECT r;
                NativeWin32.GetWindowRect(ch, out r);
                list.Add(new ControlSnapshot
                {
                    Hwnd = ch,
                    ParentHwnd = NativeWin32.GetParent(ch),
                    ClassName = GetClass(ch),
                    Text = SafeGetText(ch),
                    RelX = r.Left - winRect.Left,
                    RelY = r.Top - winRect.Top,
                    Width = r.Right - r.Left,
                    Height = r.Bottom - r.Top
                });
                return true;
            }, IntPtr.Zero);
            return list;
        }

        public static IntPtr GetFocusedControl(IntPtr topHwnd)
        {
            uint pid;
            uint tid = NativeWin32.GetWindowThreadProcessId(topHwnd, out pid);
            var gti = new NativeWin32.GUITHREADINFO();
            gti.cbSize = Marshal.SizeOf(typeof(NativeWin32.GUITHREADINFO));
            if (NativeWin32.GetGUIThreadInfo(tid, ref gti))
            {
                return gti.hwndFocus;
            }
            return IntPtr.Zero;
        }

        public static void BringToFrontAndMaximize(IntPtr hWnd)
        {
            if (NativeWin32.IsIconic(hWnd))
            {
                NativeWin32.ShowWindow(hWnd, NativeWin32.SW_RESTORE);
                Thread.Sleep(120);
            }
            if (!NativeWin32.IsZoomed(hWnd))
            {
                NativeWin32.ShowWindow(hWnd, NativeWin32.SW_MAXIMIZE);
                Thread.Sleep(150);
            }
            NativeWin32.SetForegroundWindow(hWnd);
            Thread.Sleep(80);
        }

        public static void ClickScreenPoint(int screenX, int screenY)
        {
            NativeWin32.SetCursorPos(screenX, screenY);
            Thread.Sleep(25);
            NativeWin32.mouse_event(NativeWin32.MOUSEEVENTF_LEFTDOWN, 0, 0, 0, UIntPtr.Zero);
            Thread.Sleep(30);
            NativeWin32.mouse_event(NativeWin32.MOUSEEVENTF_LEFTUP, 0, 0, 0, UIntPtr.Zero);
        }

        public static void ClickControlCenter(IntPtr hWnd)
        {
            NativeWin32.RECT r;
            if (!NativeWin32.GetWindowRect(hWnd, out r))
                throw new InvalidOperationException("Không lấy được tọa độ control ERP.");
            int cx = r.Left + (r.Right - r.Left) / 2;
            int cy = r.Top + (r.Bottom - r.Top) / 2;
            ClickScreenPoint(cx, cy);
        }

        public static void ClickControlRelative(IntPtr hWnd, int dx, int dy)
        {
            NativeWin32.RECT r;
            if (!NativeWin32.GetWindowRect(hWnd, out r))
                throw new InvalidOperationException("Không lấy được tọa độ control ERP.");
            ClickScreenPoint(r.Left + dx, r.Top + dy);
        }

        public static void SendVirtualKey(ushort vk)
        {
            var inputs = new NativeWin32.INPUT[2];
            inputs[0].type = NativeWin32.INPUT_KEYBOARD;
            inputs[0].U.ki.wVk = vk;
            inputs[0].U.ki.dwFlags = 0;

            inputs[1].type = NativeWin32.INPUT_KEYBOARD;
            inputs[1].U.ki.wVk = vk;
            inputs[1].U.ki.dwFlags = NativeWin32.KEYEVENTF_KEYUP;

            NativeWin32.SendInput(2, inputs, Marshal.SizeOf(typeof(NativeWin32.INPUT)));
        }

        public static void SendUnicodeString(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            var inputs = new NativeWin32.INPUT[text.Length * 2];
            for (int i = 0; i < text.Length; i++)
            {
                ushort ch = text[i];
                inputs[i * 2].type = NativeWin32.INPUT_KEYBOARD;
                inputs[i * 2].U.ki.wVk = 0;
                inputs[i * 2].U.ki.wScan = ch;
                inputs[i * 2].U.ki.dwFlags = NativeWin32.KEYEVENTF_UNICODE;

                inputs[i * 2 + 1].type = NativeWin32.INPUT_KEYBOARD;
                inputs[i * 2 + 1].U.ki.wVk = 0;
                inputs[i * 2 + 1].U.ki.wScan = ch;
                inputs[i * 2 + 1].U.ki.dwFlags = NativeWin32.KEYEVENTF_UNICODE | NativeWin32.KEYEVENTF_KEYUP;
            }
            NativeWin32.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(NativeWin32.INPUT)));
        }

        public static void SelectAllEditControl(IntPtr editHwnd)
        {
            IntPtr res;
            NativeWin32.SendMessageTimeout(editHwnd, NativeWin32.EM_SETSEL, IntPtr.Zero, new IntPtr(-1), NativeWin32.SMTO_ABORTIFHUNG, 800, out res);
        }

        public static void ReplaceEditControlTextDirect(IntPtr editHwnd, string text)
        {
            SelectAllEditControl(editHwnd);
            IntPtr res;
            NativeWin32.SendMessageTimeout(editHwnd, NativeWin32.EM_REPLACESEL, new IntPtr(1), text ?? "", NativeWin32.SMTO_ABORTIFHUNG, 1000, out res);
        }

        public static void EnterEditTextVerified(IntPtr editHwnd, string expectedValue, bool numericCompare, int stepDelayMs)
        {
            SelectAllEditControl(editHwnd);
            Thread.Sleep(20);
            if (string.IsNullOrEmpty(expectedValue))
            {
                SendVirtualKey(NativeWin32.VK_BACK);
            }
            else
            {
                SendUnicodeString(expectedValue);
            }
            Thread.Sleep(Math.Max(50, stepDelayMs / 2));

            if (TextMatches(SafeGetText(editHwnd), expectedValue, numericCompare)) return;

            // Fallback immune to any IME hook: EM_SETSEL + EM_REPLACESEL
            ReplaceEditControlTextDirect(editHwnd, expectedValue);
            Thread.Sleep(50);

            string actual = SafeGetText(editHwnd);
            if (!TextMatches(actual, expectedValue, numericCompare))
            {
                throw new InvalidOperationException(string.Format(
                    "Không thể điền chính xác giá trị [{0}] vào ô ERP (giá trị đọc lại: [{1}]).",
                    expectedValue, actual));
            }
        }

        public static void EnterMaskedDateVerified(IntPtr editHwnd, string expectedSlashDate, int stepDelayMs)
        {
            string current = SafeGetText(editHwnd).Trim();
            if (string.Equals(current, expectedSlashDate, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            string digits8 = expectedSlashDate.Replace("/", "").Replace("-", "").Trim();
            if (digits8.Length != 8)
                throw new InvalidOperationException("Định dạng ngày ERP phải đủ 8 chữ số yyyy/MM/dd: " + expectedSlashDate);

            SelectAllEditControl(editHwnd);
            Thread.Sleep(20);
            SendUnicodeString(digits8);
            Thread.Sleep(Math.Max(60, stepDelayMs / 2));

            if (string.Equals(SafeGetText(editHwnd).Trim(), expectedSlashDate, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            // Retry with VK_HOME positioning
            SendVirtualKey(NativeWin32.VK_HOME);
            Thread.Sleep(25);
            SendUnicodeString(digits8);
            Thread.Sleep(60);

            string after = SafeGetText(editHwnd).Trim();
            if (!string.Equals(after, expectedSlashDate, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(string.Format(
                    "Ô ngày ERP không khớp [{0}] (đọc lại: [{1}]).",
                    expectedSlashDate, after));
            }
        }

        public static decimal ParseErpDecimal(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return 0m;
            string cleaned = raw.Replace(",", "").Replace("%", "").Trim();
            decimal val;
            if (decimal.TryParse(cleaned, NumberStyles.Float, CultureInfo.InvariantCulture, out val))
                return val;
            return 0m;
        }

        public static bool IsHardwareEmergencyStopDown()
        {
            short esc = NativeWin32.GetAsyncKeyState(NativeWin32.VK_ESCAPE);
            short f12 = NativeWin32.GetAsyncKeyState(NativeWin32.VK_F12);
            return ((esc & 0x8000) != 0) || ((f12 & 0x8000) != 0);
        }

        private static bool TextMatches(string actual, string expected, bool numericCompare)
        {
            string a = (actual ?? "").Trim();
            string e = (expected ?? "").Trim();
            if (string.Equals(a, e, StringComparison.OrdinalIgnoreCase)) return true;
            if (numericCompare)
            {
                return Math.Abs(ParseErpDecimal(a) - ParseErpDecimal(e)) < 0.0001m && a.Length > 0;
            }
            return false;
        }
    }
}
