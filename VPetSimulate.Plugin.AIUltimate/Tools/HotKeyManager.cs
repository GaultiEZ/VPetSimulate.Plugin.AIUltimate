using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Input;
using LinePutScript.Localization.WPF;

namespace VPetSimulator.Plugin.AIUltimate.Tools
{
    public class HotkeyManager
    {
        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private const int HOTKEY_ID = 9000;
        private HwndSource _source;
        private Action _onHotkeyPressed;
        private IntPtr _handle;

        public HotkeyManager(Window window, Action onHotkeyPressed)
        {
            _onHotkeyPressed = onHotkeyPressed;
            var helper = new WindowInteropHelper(window);
            _handle = helper.Handle;
            _source = HwndSource.FromHwnd(_handle);
            _source.AddHook(HwndHook);
        }

        public bool Register(uint modifiers, uint key)
        {
            UnregisterHotKey(_handle, HOTKEY_ID);

            if (modifiers == 0 && key == 0)
            {
                modifiers = 0x0002 | 0x0004;
                key = 0x56;
            }

            bool success = RegisterHotKey(_handle, HOTKEY_ID, modifiers, key);
            if (success)
                Logger.Info("[Hotkey] 全局快捷键注册成功: Mod={0}, Key={1}".Translate(modifiers, key));
            else
                Logger.Warn("[Hotkey] 全局快捷键注册失败！可能被其他软件（如QQ/微信）占用，错误码: {0}".Translate(Marshal.GetLastWin32Error()));

            return success;
        }

        public void Unregister()
        {
            UnregisterHotKey(_handle, HOTKEY_ID);
        }

        private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int WM_HOTKEY = 0x0312;
            if (msg == WM_HOTKEY && wParam.ToInt32() == HOTKEY_ID)
            {
                _onHotkeyPressed?.Invoke();
                handled = true;
            }
            return IntPtr.Zero;
        }

        public void Dispose()
        {
            if (_source != null)
            {
                _source.RemoveHook(HwndHook);
                Unregister();
                _source = null;
            }
        }
    }
}