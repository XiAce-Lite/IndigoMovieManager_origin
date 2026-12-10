using System.Runtime.InteropServices;

namespace IndigoMovieManager.Services
{
    /// <summary>
    /// HWND の親子関係。WebView2 は別プロセスの子 HWND になることがある。
    /// </summary>
    internal static class WindowTree
    {
        public static bool IsUnderRoot(IntPtr hwnd, IntPtr root)
        {
            return IsUnderRoot(hwnd, root, GetWalkParent);
        }

        public static bool IsUnderRoot(IntPtr hwnd, IntPtr root, Func<IntPtr, IntPtr> getParent)
        {
            if (hwnd == IntPtr.Zero || root == IntPtr.Zero || getParent == null)
            {
                return false;
            }

            if (hwnd == root)
            {
                return true;
            }

            IntPtr current = hwnd;
            var seen = new HashSet<nint>();
            while (current != IntPtr.Zero && seen.Add((nint)current))
            {
                IntPtr parent = getParent(current);
                if (parent == root)
                {
                    return true;
                }

                if (parent == IntPtr.Zero || parent == current)
                {
                    break;
                }

                current = parent;
            }

            return false;
        }

        public static bool IsRootReceivingInput(IntPtr root)
        {
            if (root == IntPtr.Zero)
            {
                return false;
            }

            IntPtr foreground = GetForegroundWindow();
            if (IsUnderRoot(foreground, root))
            {
                return true;
            }

            uint threadId = GetWindowThreadProcessId(root, out _);
            var info = new GuiThreadInfo { CbSize = (uint)Marshal.SizeOf<GuiThreadInfo>() };
            if (!GetGUIThreadInfo(threadId, ref info))
            {
                return false;
            }

            return IsUnderRoot(info.HwndActive, root) || IsUnderRoot(info.HwndFocus, root);
        }

        private static IntPtr GetWalkParent(IntPtr hwnd)
        {
            IntPtr desktop = GetDesktopWindow();
            IntPtr parent = GetAncestor(hwnd, GaParent);
            if (parent == IntPtr.Zero || parent == hwnd || parent == desktop)
            {
                parent = GetParent(hwnd);
            }

            if (parent == hwnd || parent == desktop)
            {
                return IntPtr.Zero;
            }

            return parent;
        }

        private const int GaParent = 1;

        [StructLayout(LayoutKind.Sequential)]
        private struct GuiThreadInfo
        {
            public uint CbSize;
            public uint Flags;
            public IntPtr HwndActive;
            public IntPtr HwndFocus;
            public IntPtr HwndCapture;
            public IntPtr HwndMenuOwner;
            public IntPtr HwndMoveSize;
            public IntPtr HwndCaret;
            public int CaretLeft;
            public int CaretTop;
            public int CaretRight;
            public int CaretBottom;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetAncestor(IntPtr hWnd, int gaFlags);

        [DllImport("user32.dll")]
        private static extern IntPtr GetParent(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDesktopWindow();

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern bool GetGUIThreadInfo(uint idThread, ref GuiThreadInfo lpgui);
    }
}

