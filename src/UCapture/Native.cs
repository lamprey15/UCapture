using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using Drawing=System.Drawing;
namespace UCapture;
internal sealed record WindowTarget(IntPtr Handle, Drawing.Rectangle Bounds);
internal static class Native {
    [StructLayout(LayoutKind.Sequential)] internal struct NativePoint {public int X,Y;}
    [StructLayout(LayoutKind.Sequential)] internal struct NativeRect {public int Left,Top,Right,Bottom;}
    [DllImport("user32.dll")] internal static extern IntPtr SendMessage(IntPtr handle,int message,IntPtr parameter,IntPtr data);
    [DllImport("user32.dll")] internal static extern bool AllowSetForegroundWindow(uint processId);
    [DllImport("user32.dll")] internal static extern bool RegisterHotKey(IntPtr h,int id,uint modifiers,uint key);
    [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr h,int id);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
    [DllImport("user32.dll")] internal static extern bool GetCursorPos(out NativePoint point);
    [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
    [DllImport("user32.dll")] internal static extern bool SetCursorPos(int x,int y);
    [DllImport("user32.dll",EntryPoint="mouse_event")] internal static extern void MouseEvent(uint flags,uint x,uint y,uint data,UIntPtr extra);
    delegate bool EnumProc(IntPtr h,IntPtr p);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc callback,IntPtr p);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr h,out NativeRect rect);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int attr,out NativeRect rect,int size);
    [DllImport("dwmapi.dll",EntryPoint="DwmGetWindowAttribute")] static extern int GetCloaked(IntPtr h,int attr,out int value,int size);
    internal static bool TryCaptureHotkey(int message,IntPtr parameter,out CaptureMode mode){
        mode=default;if(message!=0x312)return false;
        long id=parameter.ToInt64();if(id<100||id>102)return false;mode=(CaptureMode)(id-100);return true;
    }
    internal static Drawing.Size ResultWindowSize(int width,int height,Drawing.Size work,double scaleX,double scaleY)=>new(
        (int)Math.Clamp(width+320*scaleX,Math.Min(1000*scaleX,work.Width),work.Width),
        (int)Math.Clamp(height+220*scaleY,Math.Min(540*scaleY,work.Height),work.Height));
    internal static List<WindowTarget> Windows(){
        var result=new List<WindowTarget>();uint own=(uint)Environment.ProcessId;
        EnumWindows((h,_)=>{GetWindowThreadProcessId(h,out uint pid);if(pid==own||!IsWindowVisible(h)||IsIconic(h))return true;
            if(GetCloaked(h,14,out int cloaked,4)==0&&cloaked!=0)return true;
            if(DwmGetWindowAttribute(h,9,out var r,16)!=0&&!GetWindowRect(h,out r))return true;
            if(r.Right>r.Left&&r.Bottom>r.Top)result.Add(new(h,Drawing.Rectangle.FromLTRB(r.Left,r.Top,r.Right,r.Bottom)));return true;
        },IntPtr.Zero);return result;
    }
    internal static BitmapSource Snapshot(Drawing.Rectangle r){
        BitmapTools.ValidateDimensions(r.Width,r.Height);
        using var bitmap=new Drawing.Bitmap(r.Width,r.Height);
        using(var g=Drawing.Graphics.FromImage(bitmap))g.CopyFromScreen(r.Location,Drawing.Point.Empty,r.Size);
        var h=bitmap.GetHbitmap();try{var image=Imaging.CreateBitmapSourceFromHBitmap(h,IntPtr.Zero,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());image.Freeze();return image;}finally{DeleteObject(h);}
    }
}
