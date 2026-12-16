using System;
using System.Reflection;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
namespace UCapture;
internal static class Brand
{
    internal static readonly System.Drawing.Icon TrayIcon=Load();
    static System.Drawing.Icon Load(){using var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("UCapture.Assets.UCapture.ico")??throw new InvalidOperationException("앱 아이콘을 찾을 수 없습니다.");using var icon=new System.Drawing.Icon(stream);return (System.Drawing.Icon)icon.Clone();}
    internal static BitmapSource WindowIcon {get{var image=Imaging.CreateBitmapSourceFromHIcon(TrayIcon.Handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());image.Freeze();return image;}}
}
