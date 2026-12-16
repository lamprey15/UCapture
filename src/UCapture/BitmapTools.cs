using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace UCapture;
internal static class BitmapTools {
    internal static BitmapSource Detach(BitmapSource source){var converted=new FormatConvertedBitmap(source,PixelFormats.Bgra32,null,0);int stride=checked(source.PixelWidth*4);var pixels=new byte[checked(stride*source.PixelHeight)];converted.CopyPixels(pixels,stride,0);var image=BitmapSource.Create(source.PixelWidth,source.PixelHeight,96,96,PixelFormats.Bgra32,null,pixels,stride);image.Freeze();return image;}
    internal static BitmapSource Load(string path,int width=0){var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.CreateOptions=BitmapCreateOptions.IgnoreImageCache;if(width>0)b.DecodePixelWidth=width;b.UriSource=new Uri(path);b.EndInit();b.Freeze();return b;}
    internal static void WriteImage(BitmapSource image,string path,bool jpeg=false){BitmapEncoder e=jpeg?new JpegBitmapEncoder{QualityLevel=95}:new PngBitmapEncoder();e.Frames.Add(BitmapFrame.Create(image));using var stream=File.Create(path);e.Save(stream);}
    internal static void AtomicPng(BitmapSource image,string path){var temp=path+".tmp";try{WriteImage(image,temp);File.Move(temp,path,true);}finally{if(File.Exists(temp))File.Delete(temp);}}
    internal static BitmapSource Thumbnail(BitmapSource image){double factor=Math.Min(1,200.0/image.PixelWidth);var t=new TransformedBitmap(image,new ScaleTransform(factor,factor));t.Freeze();return Detach(t);}
    internal static async Task CopyAsync(BitmapSource image){for(int i=0;;i++){try{Clipboard.SetImage(image);return;}catch(System.Runtime.InteropServices.COMException)when(i<3){await Task.Delay(70);}}}
}
