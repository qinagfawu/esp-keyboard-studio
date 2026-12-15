using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace EspKeyboardStudio
{
    /// <summary>前台窗口判断（只判断是否属于当前进程，不读取窗口标题或内容）。</summary>
    public static class WindowUtil
    {
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        private static readonly uint CurrentProcessId = (uint)Process.GetCurrentProcess().Id;

        public static bool IsCurrentProcessForeground()
        {
            IntPtr foreground = GetForegroundWindow();
            if (foreground == IntPtr.Zero) return false;
            uint processId;
            GetWindowThreadProcessId(foreground, out processId);
            return processId == CurrentProcessId;
        }

        /// <summary>
        /// 尝试把指定窗口带到前台。托盘图标点击后 Windows 可能只给 Explorer 前台权限，
        /// 这里通过临时附加前台线程输入队列来绕过焦点锁。
        /// </summary>
        public static void RestoreWindow(IntPtr hWnd)
        {
            if (hWnd != IntPtr.Zero)
                ShowWindow(hWnd, 9); // SW_RESTORE
        }

        public static bool ForceForeground(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero) return false;
            IntPtr foreground = GetForegroundWindow();
            uint foregroundPid;
            uint foregroundThread = GetWindowThreadProcessId(foreground, out foregroundPid);
            uint currentThread = GetCurrentThreadId();
            bool attached = false;
            if (foregroundThread != 0 && foregroundThread != currentThread)
                attached = AttachThreadInput(currentThread, foregroundThread, true);
            bool ok = SetForegroundWindow(hWnd);
            if (attached)
                AttachThreadInput(currentThread, foregroundThread, false);
            return ok;
        }
    }
}
