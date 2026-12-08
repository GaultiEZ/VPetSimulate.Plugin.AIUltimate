using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Diagnostics;
using LinePutScript.Localization.WPF;

namespace VPetSimulator.Plugin.AIUltimate.Tools
{

    public static class ScreenHelper
    {

        public static Task<string> CaptureScreenAsync()
        {
            return Task.Run(() =>
            {
                try
                {
                    int width = (int)SystemParameters.PrimaryScreenWidth;
                    int height = (int)SystemParameters.PrimaryScreenHeight;

                    using var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
                    using (var graphics = Graphics.FromImage(bitmap))
                    {

                        graphics.CopyFromScreen(0, 0, 0, 0, new System.Drawing.Size(width, height), CopyPixelOperation.SourceCopy);
                    }

                    return BitmapToBase64(bitmap);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("[CaptureScreen] 失败: {0}".Translate(ex.Message));
                    return null;
                }
            });
        }

        public static Task<string> CaptureWindowAsync(IntPtr windowHandle)
        {
            return Task.Run(() =>
            {
                if (windowHandle == IntPtr.Zero || !IsWindow(windowHandle) || IsIconic(windowHandle))
                    return null;

                try
                {

                    if (!GetWindowRect(windowHandle, out RECT rect)) return null;
                    int width = rect.Right - rect.Left;
                    int height = rect.Bottom - rect.Top;

                    if (width <= 0 || height <= 0) return null;

                    using var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
                    using (var graphics = Graphics.FromImage(bitmap))
                    {
                        IntPtr hdc = graphics.GetHdc();
                        try
                        {

                            bool result = PrintWindow(windowHandle, hdc, 2);
                            if (!result)
                            {

                                PrintWindow(windowHandle, hdc, 0);
                            }
                        }
                        finally
                        {
                            graphics.ReleaseHdc(hdc);
                        }
                    }

                    return BitmapToBase64(bitmap);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("[CaptureWindow] 失败: {0}".Translate(ex.Message));
                    return null;
                }
            });
        }

        public static string GetForegroundProcessName()
        {
            try
            {

                IntPtr hwnd = GetForegroundWindow();
                if (hwnd == IntPtr.Zero) return null;

                GetWindowThreadProcessId(hwnd, out uint pid);
                if (pid == 0) return null;

                using var process = Process.GetProcessById((int)pid);
                return process.ProcessName;
            }
            catch (Exception ex)
            {

                Debug.WriteLine("[GetForegroundProcessName] 失败: {0}".Translate(ex.Message));
                return null;
            }
        }

        private static string BitmapToBase64(Bitmap bitmap)
        {
            using var ms = new MemoryStream();

            bitmap.Save(ms, ImageFormat.Jpeg);

            return "data:image/jpeg;base64," + Convert.ToBase64String(ms.ToArray());
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint nFlags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
    }
}