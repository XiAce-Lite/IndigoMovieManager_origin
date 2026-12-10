using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace IndigoMovieManager.Services
{
    /// <summary>
    /// WebView2 など HwndHost が F12 を先取りしても、前景が自ウィンドウ配下なら拾う。
    /// RegisterHotKey はシステム全体から F12 を奪うので使わない。
    /// </summary>
    internal sealed class ForegroundFunctionKeyHook : IDisposable
    {
        private const int WhKeyboardLl = 13;
        private const int WmKeydown = 0x0100;
        private const int WmSyskeydown = 0x0104;
        private const int VkShift = 0x10;
        private const int VkControl = 0x11;
        private const int VkMenu = 0x12;
        private const int VkLwin = 0x5B;
        private const int VkRwin = 0x5C;

        private readonly IntPtr _rootHwnd;
        private readonly Dispatcher _dispatcher;
        private readonly Action _onF12;
        private readonly LowLevelKeyboardProc _proc;
        private IntPtr _hook;
        private bool _disposed;

        public bool IsInstalled => _hook != IntPtr.Zero;

        public ForegroundFunctionKeyHook(IntPtr rootHwnd, Dispatcher dispatcher, Action onF12)
        {
            _rootHwnd = rootHwnd;
            _dispatcher = dispatcher;
            _onF12 = onF12;
            _proc = HookCallback;
            _hook = SetWindowsHookEx(WhKeyboardLl, _proc, GetModuleHandle(null), 0);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (_hook != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_hook);
                _hook = IntPtr.Zero;
            }

            GC.SuppressFinalize(this);
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            int msg = unchecked((int)wParam.ToInt64());
            if (nCode >= 0
                && (msg == WmKeydown || msg == WmSyskeydown)
                && lParam != IntPtr.Zero)
            {
                int vk = Marshal.ReadInt32(lParam);
                int flags = Marshal.ReadInt32(lParam, 8);
                if (FunctionKeyGesture.IsUnmodifiedF12KeyDown(
                        vk,
                        flags,
                        IsKeyDown(VkShift),
                        IsKeyDown(VkControl),
                        IsKeyDown(VkMenu),
                        IsKeyDown(VkLwin) || IsKeyDown(VkRwin))
                    && WindowTree.IsRootReceivingInput(_rootHwnd))
                {
                    Dispatcher dispatcher = _dispatcher;
                    Action action = _onF12;
                    if (dispatcher != null && action != null)
                    {
                        _ = dispatcher.BeginInvoke(action);
                    }

                    return (IntPtr)1;
                }
            }

            return CallNextHookEx(_hook, nCode, wParam, lParam);
        }

        private static bool IsKeyDown(int virtualKey)
        {
            return (GetAsyncKeyState(virtualKey) & 0x8000) != 0;
        }

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);
    }
}
