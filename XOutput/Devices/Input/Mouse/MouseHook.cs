using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Input;

namespace XOutput.Devices.Input.Mouse
{
    public class MouseHook : IDisposable
    {
        public event MouseHookEvent MouseEvent;
        private IntPtr hookPtr = IntPtr.Zero;
        private HookProc hook;

        public void StartHook()
        {
            hook = (nCode, wParam, lParam) =>
            {
                if (nCode >= 0)
                {
                    var args = MouseHookEventArgs.Create((MouseMessage)wParam.ToInt64(), lParam);
                    if (args != null)
                    {
                        MouseEvent?.Invoke(args);
                    }
                }
                return NativeMethods.CallNextHookEx(hookPtr, nCode, wParam, lParam);
            };
            IntPtr hMod = NativeMethods.GetModuleHandle(null);
            hookPtr = NativeMethods.SetWindowsHookEx(HookType.WH_MOUSE_LL, hook, hMod, 0);
            if (hookPtr == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to set MouseHook");
            }
        }

        public void Dispose()
        {
            if (hookPtr != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(hookPtr);
                hookPtr = IntPtr.Zero;
            }
        }
    }

    public class MouseHookEventArgs
    {
        public MouseButton Button { get; set; }
        public MouseButtonState State { get; set; }

        internal MouseHookEventArgs(MouseButton button, MouseButtonState state)
        {
            Button = button;
            State = state;
        }

        internal static MouseHookEventArgs Create(MouseMessage wParam, IntPtr lParam)
        {
            switch (wParam)
            {
                case MouseMessage.WM_LBUTTONDOWN:
                    return new MouseHookEventArgs(MouseButton.Left, MouseButtonState.Pressed);
                case MouseMessage.WM_LBUTTONUP:
                    return new MouseHookEventArgs(MouseButton.Left, MouseButtonState.Released);
                case MouseMessage.WM_RBUTTONDOWN:
                    return new MouseHookEventArgs(MouseButton.Right, MouseButtonState.Pressed);
                case MouseMessage.WM_RBUTTONUP:
                    return new MouseHookEventArgs(MouseButton.Right, MouseButtonState.Released);
                case MouseMessage.WM_MBUTTONDOWN:
                    return new MouseHookEventArgs(MouseButton.Middle, MouseButtonState.Pressed);
                case MouseMessage.WM_MBUTTONUP:
                    return new MouseHookEventArgs(MouseButton.Middle, MouseButtonState.Released);
                case MouseMessage.WM_XBUTTONDOWN:
                    return new MouseHookEventArgs(GetButton(lParam), MouseButtonState.Pressed);
                case MouseMessage.WM_XBUTTONUP:
                    return new MouseHookEventArgs(GetButton(lParam), MouseButtonState.Released);
                default:
                    return null;
            }
        }

        internal static MouseButton GetButton(IntPtr lParam)
        {
            MSLLHOOKSTRUCT msLLHookStruct = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
            return ((msLLHookStruct.mouseData >> 16) & 0xFFFF) == 1 ? MouseButton.XButton1 : MouseButton.XButton2;
        }
    }

    public delegate void MouseHookEvent(MouseHookEventArgs args);

    internal delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

    internal static class NativeMethods
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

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
    }
}
