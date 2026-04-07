using System;

namespace ManagedDoom.Silk
{
    internal static class SilkPlatform
    {
        public static IDoomWindow CreateWindow(int width, int height, string title, bool fullscreen)
        {
            if (OperatingSystem.IsWindows())
            {
                return new Win32Window(width, height, title, fullscreen);
            }

            return new LinuxWindow(width, height, title, fullscreen);
        }

        public static (int width, int height) GetScreenResolution()
        {
            if (OperatingSystem.IsWindows())
            {
                return Win32Window.GetScreenResolution();
            }

            return (640, 400);
        }
    }
}
