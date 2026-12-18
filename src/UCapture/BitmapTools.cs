using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace UCapture;
internal static class BitmapTools {
    internal static BitmapSource Detach(BitmapSource source){ValidateDimensions(source.PixelWidth,source.PixelHeight);var converted=new FormatConvertedBitmap(source,PixelFormats.Bgra32,null,0);int stride=checked(source.PixelWidth*4);var pixels=new byte[checked(stride*source.PixelHeight)];converted.CopyPixels(pixels,stride,0);var image=BitmapSource.Create(source.PixelWidth,source.PixelHeight,96,96,PixelFormats.Bgra32,null,pixels,stride);image.Freeze();return image;}
    internal const long MaxImagePixels=40_000_000;
    internal static void ValidateDimensions(int width,int height){if(width<=0||height<=0||(long)width*height>MaxImagePixels)throw new InvalidDataException("이미지가 너무 큽니다. 4천만 픽셀 이하 이미지를 사용하세요.");}
    internal static BitmapSource Load(string path,int width=0){
        // Read dimensions before decoding the full pixel buffer.
        string local=Path.GetFullPath(path);
        using(var input=File.OpenRead(local)){
            var decoder=BitmapDecoder.Create(input,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.None);
            var frame=decoder.Frames[0];ValidateDimensions(frame.PixelWidth,frame.PixelHeight);
        }
        var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.CreateOptions=BitmapCreateOptions.IgnoreImageCache;if(width>0)b.DecodePixelWidth=width;b.UriSource=new Uri(local);b.EndInit();b.Freeze();return b;
    }
    internal static void WriteImage(BitmapSource image,string path,bool jpeg=false){BitmapEncoder e=jpeg?new JpegBitmapEncoder{QualityLevel=95}:new PngBitmapEncoder();e.Frames.Add(BitmapFrame.Create(image));using var stream=File.Create(path);e.Save(stream);}
    internal static void AtomicPng(BitmapSource image,string path){var temp=path+".tmp";try{WriteImage(image,temp);File.Move(temp,path,true);}finally{if(File.Exists(temp))File.Delete(temp);}}
    internal static BitmapSource Thumbnail(BitmapSource image){double factor=Math.Min(1,200.0/image.PixelWidth);var t=new TransformedBitmap(image,new ScaleTransform(factor,factor));t.Freeze();return Detach(t);}
    internal static async Task CopyTextAsync(string value){for(int i=0;;i++){try{
            var data=new DataObject();data.SetText(value,TextDataFormat.UnicodeText);
            data.SetData("CanIncludeInClipboardHistory",new MemoryStream(new byte[4]));
            data.SetData("CanUploadToCloudClipboard",new MemoryStream(new byte[4]));
            Clipboard.SetDataObject(data,true);return;
        }catch(System.Runtime.InteropServices.COMException)when(i<3){await Task.Delay(70);}}}
    internal static async Task CopyAsync(BitmapSource image){for(int i=0;;i++){try{
            var data=new DataObject();data.SetImage(image);
            data.SetData("CanIncludeInClipboardHistory",new MemoryStream(new byte[4]));
            data.SetData("CanUploadToCloudClipboard",new MemoryStream(new byte[4]));
            Clipboard.SetDataObject(data,true);return;
        }catch(System.Runtime.InteropServices.COMException)when(i<3){await Task.Delay(70);}}}
}
