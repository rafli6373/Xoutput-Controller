using NLog;
using System;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using XOutput.DependencyInjection;

namespace XOutput.App.Devices.Input.Keyboard
{
    public class KeyboardHook : IDisposable
    {
        private static readonly ILogger logger = LogManager.GetCurrentClassLogger();
        public event KeyboardHookEvent KeyboardEvent;
        private IntPtr hookPtr = IntPtr.Zero;
        private HookProc hook;
        private readonly ConcurrentDictionary<KeyboardButton, bool> state = new ConcurrentDictionary<KeyboardButton, bool>();
        private bool disposed;

        [ResolverMethod]
        public KeyboardHook()
        {
            foreach (var button in Enum.GetValues(typeof(KeyboardButton)).OfType<KeyboardButton>())
            {
                state[button] = false;
            }
        }

        public void StartHook()
        {
            if (hookPtr != IntPtr.Zero)
            {
                return;
            }
            hook = (nCode, wParam, lParam) =>
            {
                if (nCode >= 0)
                {
                    var args = KeyboardHookEventArgs.Create((KeyboardMessage)wParam, lParam);
                    if (args != null)
                    {
                        state[args.Button] = args.Pressed;
                        KeyboardEvent?.Invoke(args);
                    }
                }
                return NativeMethods.CallNextHookEx(hookPtr, nCode, wParam, lParam);
            };
            hookPtr = NativeMethods.SetWindowsHookEx(HookType.WH_KEYBOARD_LL, hook, IntPtr.Zero, 0);
            if (hookPtr == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to set KeyboardHook");
            }
            logger.Info("Keyboard Windows API hook is set up");
        }

        public void StopHook() {
            if (hookPtr == IntPtr.Zero)
            {
                return;
            }
            if (!NativeMethods.UnhookWindowsHookEx(hookPtr))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to clear KeyboardHook");
            }
            hookPtr = IntPtr.Zero;
        }

        public bool IsPressed(KeyboardButton button)
        {
            return state.TryGetValue(button, out var pressed) && pressed;
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (disposed)
            {
                return;
            }
            if (disposing)
            {
                if (hookPtr != IntPtr.Zero)
                {
                    if (!NativeMethods.UnhookWindowsHookEx(hookPtr))
                    {
                        logger.Warn("Unable to clear KeyboardHook during dispose");
                    }
                    hookPtr = IntPtr.Zero;
                }
            }
            disposed = true;
        }
    }

    public class KeyboardHookEventArgs
    {
        public KeyboardButton Button { get; set; }
        public bool Pressed { get; set; }

        internal KeyboardHookEventArgs(KeyboardButton button, bool pressed)
        {
            Button = button;
            Pressed = pressed;
        }

        internal static KeyboardHookEventArgs Create(KeyboardMessage wParam, IntPtr lParam)
        {
            switch (wParam)
            {
                case KeyboardMessage.WM_KEYDOWN:
                case KeyboardMessage.WM_SYSKEYDOWN:
                    return new KeyboardHookEventArgs(GetButton(lParam), true);
                case KeyboardMessage.WM_KEYUP:
                case KeyboardMessage.WM_SYSKEYUP:
                    return new KeyboardHookEventArgs(GetButton(lParam), false);
                default:
                    return null;
            }
        }

        internal static KeyboardButton GetButton(IntPtr lParam)
        {
            KBDLLHOOKSTRUCT kbDLLHookStruct = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
            return (KeyboardButton)kbDLLHookStruct.vkCode;
        }
    }

    public delegate void KeyboardHookEvent(KeyboardHookEventArgs args);

    internal delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

    internal class NativeMethods
    {
        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(HookType hookType, HookProc callback, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
    }

    internal enum HookType
    {
        WH_KEYBOARD = 2,
        WH_MOUSE = 7,
        WH_KEYBOARD_LL = 13,
        WH_MOUSE_LL = 14
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct POINT
    {
        public int x;
        public int y;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MOUSEHOOKSTRUCT
    {
        public POINT pt;
        public IntPtr hwnd;
        public uint wHitTestCode;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MSLLHOOKSTRUCT
    {
        public POINT pt;
        public int mouseData;
        public int flags;
        public int time;
        public IntPtr dwExtraInfo;
    }

    internal enum MouseMessage
    {
        WM_MOUSEMOVE = 0x0200,
        WM_LBUTTONDOWN = 0x0201,
        WM_LBUTTONUP = 0x0202,
        WM_LBUTTONDBLCLK = 0x0203,
        WM_RBUTTONDOWN = 0x0204,
        WM_RBUTTONUP = 0x0205,
        WM_RBUTTONDBLCLK = 0x0206,
        WM_MBUTTONDOWN = 0x0207,
        WM_MBUTTONUP = 0x0208,
        WM_MBUTTONDBLCLK = 0x0209,
        WM_XBUTTONDOWN = 0x020B,
        WM_XBUTTONUP = 0x020C,

        WM_MOUSEWHEEL = 0x020A,
        WM_MOUSEHWHEEL = 0x020E,

        WM_NCMOUSEMOVE = 0x00A0,
        WM_NCLBUTTONDOWN = 0x00A1,
        WM_NCLBUTTONUP = 0x00A2,
        WM_NCLBUTTONDBLCLK = 0x00A3,
        WM_NCRBUTTONDOWN = 0x00A4,
        WM_NCRBUTTONUP = 0x00A5,
        WM_NCRBUTTONDBLCLK = 0x00A6,
        WM_NCMBUTTONDOWN = 0x00A7,
        WM_NCMBUTTONUP = 0x00A8,
        WM_NCMBUTTONDBLCLK = 0x00A9
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct KBDLLHOOKSTRUCT
    {
        public uint vkCode;
        public uint scanCode;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    internal enum KeyboardMessage
    {
        WM_KEYDOWN = 0x0100,
        WM_KEYUP = 0x0101,
        WM_SYSKEYDOWN = 0x0104,
        WM_SYSKEYUP = 0x0105
    }
}
