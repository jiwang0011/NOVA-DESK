using System.Runtime.InteropServices;

namespace NovaDesk;

static class DesktopIconRefresh
{
    const int AssociationChanged = 0x08000000;
    const uint Flush = 0x1000;
    const int DesktopWindow = 8;
    const int NeedDispatch = 1;

    [DllImport("shell32.dll")]
    static extern void SHChangeNotify(int change, uint flags, IntPtr first, IntPtr second);

    public static bool Refresh()
    {
        SHChangeNotify(AssociationChanged, Flush, IntPtr.Zero, IntPtr.Zero);
        object windows = null, dispatch = null;
        IShellBrowser browser = null;
        IShellView view = null;
        try
        {
            windows = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39"), true));
            object location = 0;
            object root = null;
            dispatch = ((dynamic)windows).FindWindowSW(ref location, ref root, DesktopWindow, out int hwnd, NeedDispatch);
            if (dispatch is not IComServiceProvider services) return false;
            var service = new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837");
            var interfaceId = typeof(IShellBrowser).GUID;
            services.QueryService(ref service, ref interfaceId, out browser);
            browser.QueryActiveShellView(out view);
            view.Refresh();
            return true;
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
        {
            System.Diagnostics.Trace.WriteLine(ex);
            return false;
        }
        finally
        {
            if (view != null) Marshal.ReleaseComObject(view);
            if (browser != null) Marshal.ReleaseComObject(browser);
            if (dispatch != null) Marshal.ReleaseComObject(dispatch);
            if (windows != null) Marshal.ReleaseComObject(windows);
        }
    }

    [ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IComServiceProvider
    {
        void QueryService(ref Guid service, ref Guid interfaceId, out IShellBrowser browser);
    }

    [ComImport, Guid("000214E2-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellBrowser
    {
        void GetWindow(out IntPtr window);
        void ContextSensitiveHelp(int enterMode);
        void InsertMenusSB(IntPtr menu, IntPtr menuWidths);
        void SetMenuSB(IntPtr menu, IntPtr descriptor, IntPtr activeObject);
        void RemoveMenusSB(IntPtr menu);
        void SetStatusTextSB([MarshalAs(UnmanagedType.LPWStr)] string text);
        void EnableModelessSB(int enabled);
        void TranslateAcceleratorSB(IntPtr message, ushort id);
        void BrowseObject(IntPtr item, uint flags);
        void GetViewStateStream(uint mode, out IntPtr stream);
        void GetControlWindow(uint id, out IntPtr window);
        void SendControlMsg(uint id, uint message, IntPtr wParam, IntPtr lParam, out IntPtr result);
        void QueryActiveShellView(out IShellView view);
    }

    [ComImport, Guid("000214E3-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellView
    {
        void GetWindow(out IntPtr window);
        void ContextSensitiveHelp(int enterMode);
        void TranslateAccelerator(IntPtr message);
        void EnableModeless(int enabled);
        void UIActivate(uint state);
        void Refresh();
    }
}
