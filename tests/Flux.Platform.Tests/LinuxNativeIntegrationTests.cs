using System.Diagnostics;
using System.Runtime.InteropServices;
using Flux.Platform.Linux;

namespace Flux.Platform.Tests;

public sealed class LinuxNativeIntegrationTests
{

    [Fact]
    public void X11CanIdentifyAnOwnedWindowAndRequestRestackingWithoutChangingFocus()
    {
        if (!OperatingSystem.IsLinux() || !X11WindowSystem.IsAvailable)
        {
            Assert.Skip("Requires a Linux X11 desktop session.");
            return;
        }
        var display = XOpenDisplay(0);
        Assert.NotEqual(0, display);
        var window = XCreateSimpleWindow(display, XDefaultRootWindow(display), 40, 40, 80, 80, 0, 0, 0);
        var pid = Marshal.AllocHGlobal(nint.Size);
        try
        {
            var attributes = new XSetWindowAttributes { OverrideRedirect = 1 };
            XChangeWindowAttributes(display, window, 1 << 9, ref attributes);
            Marshal.WriteIntPtr(pid, Environment.ProcessId);
            XChangeProperty(display, window, XInternAtom(display, "_NET_WM_PID", 0), 6, 32, 0, pid, 1);
            XMapRaised(display, window);
            XSync(display, 0);
            XTranslateCoordinates(display, window, XDefaultRootWindow(display), 20, 20, out var x, out var y, out _);
            Assert.Equal(Process.GetCurrentProcess().ProcessName, X11WindowSystem.ProcessNameAt(x, y));
            XGetInputFocus(display, out var previousFocus, out _);
            X11WindowSystem.RaiseTopmost((nint)window);
            XSync(display, 0);
            XGetInputFocus(display, out var currentFocus, out _);
            Assert.Equal(previousFocus, currentFocus);
        }
        finally
        {
            Marshal.FreeHGlobal(pid);
            XDestroyWindow(display, window);
            XCloseDisplay(display);
        }
    }

    [DllImport("libX11.so.6")] private static extern nint XOpenDisplay(nint name);
    [DllImport("libX11.so.6")] private static extern int XCloseDisplay(nint display);
    [DllImport("libX11.so.6")] private static extern nuint XDefaultRootWindow(nint display);
    [DllImport("libX11.so.6")] private static extern nuint XCreateSimpleWindow(nint display, nuint parent, int x, int y, uint width, uint height, uint borderWidth, nuint border, nuint background);
    [DllImport("libX11.so.6")] private static extern int XDestroyWindow(nint display, nuint window);
    [DllImport("libX11.so.6")] private static extern nuint XInternAtom(nint display, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, int onlyIfExists);
    [DllImport("libX11.so.6")] private static extern int XChangeProperty(nint display, nuint window, nuint property, nuint type, int format, int mode, nint data, int count);
    [DllImport("libX11.so.6")] private static extern int XMapRaised(nint display, nuint window);
    [DllImport("libX11.so.6")] private static extern int XSync(nint display, int discard);
    [DllImport("libX11.so.6")] private static extern int XGetInputFocus(nint display, out nuint focus, out int revertTo);
    [DllImport("libX11.so.6")] private static extern int XTranslateCoordinates(nint display, nuint source, nuint destination, int x, int y, out int destinationX, out int destinationY, out nuint child);
    [DllImport("libX11.so.6")] private static extern int XChangeWindowAttributes(nint display, nuint window, nuint mask, ref XSetWindowAttributes attributes);

    [StructLayout(LayoutKind.Sequential)]
    private struct XSetWindowAttributes
    {
        public nuint BackgroundPixmap;
        public nuint BackgroundPixel;
        public nuint BorderPixmap;
        public nuint BorderPixel;
        public int BitGravity;
        public int WinGravity;
        public int BackingStore;
        public nuint BackingPlanes;
        public nuint BackingPixel;
        public int SaveUnder;
        public nint EventMask;
        public nint DoNotPropagateMask;
        public int OverrideRedirect;
        public nuint Colormap;
        public nuint Cursor;
    }
}
