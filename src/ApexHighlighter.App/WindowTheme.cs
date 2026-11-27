using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace ApexHighlighter.App;

// =====================================================================================
// WindowTheme.cs — 讓視窗標題列跟隨深色介面（Windows 10/11 DWM）
// =====================================================================================

internal static class WindowTheme
{
    private const int DwmwaUseImmersiveDarkModeOld = 19;
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaBorderColor = 34;
    private const int DwmwaCaptionColor = 35;
    private const int DwmwaTextColor = 36;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint hwnd, int attr, ref int attrValue, int attrSize);

    /// <summary>Applies dark mode and a matching caption/border color to a WPF window's native title bar.</summary>
    public static void ApplyDarkTitleBar(Window window, Color captionColor)
    {
        window.SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == 0) return;

            int dark = 1;
            if (DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref dark, sizeof(int)) != 0)
                DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkModeOld, ref dark, sizeof(int));

            // Windows 11 (build 22000+): match exact window background, foreground text, and border.
            int caption = ToColorRef(captionColor);
            int text = ToColorRef(Color.FromRgb(0xE6, 0xE8, 0xEE));
            int border = ToColorRef(Color.FromRgb(0x2E, 0x32, 0x3B));
            DwmSetWindowAttribute(hwnd, DwmwaCaptionColor, ref caption, sizeof(int));
            DwmSetWindowAttribute(hwnd, DwmwaTextColor, ref text, sizeof(int));
            DwmSetWindowAttribute(hwnd, DwmwaBorderColor, ref border, sizeof(int));
        };
    }

    // Win32 COLORREF is 0x00BBGGRR.
    private static int ToColorRef(Color c) => c.R | (c.G << 8) | (c.B << 16);
}
