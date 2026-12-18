using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using TesseractOCR;
using TesseractOCR.Enums;
namespace UCapture;
internal static class OcrService {
    internal const long MaxPixels=8_000_000;
    static readonly SemaphoreSlim gate=new(1,1);
    // Keep the native modules loaded for the process lifetime; never search the working directory.
    static readonly Lazy<IntPtr[]> nativeModules=new(()=>{
        var modules=new System.Collections.Generic.List<IntPtr>();
        foreach(string name in new[]{"leptonica-1.87.0.dll","tesseract55.dll"}){
            string root=AppContext.BaseDirectory;
            string path=Path.Combine(root,name);
            if(!File.Exists(path))path=Path.Combine(root,"runtimes","win-x64","native",name);
            if(!File.Exists(path))throw new FileNotFoundException("설치된 OCR 라이브러리가 없습니다. 다시 설치하세요.",name);
            modules.Add(NativeLibrary.Load(path,typeof(OcrService).Assembly,DllImportSearchPath.UseDllDirectoryForDependencies|DllImportSearchPath.System32));
        }
        return modules.ToArray();
    });
    internal static Int32Rect Selection(Point a,Point b,int width,int height){
        double left=Math.Clamp(Math.Min(a.X,b.X),0,width),top=Math.Clamp(Math.Min(a.Y,b.Y),0,height);
        double right=Math.Clamp(Math.Max(a.X,b.X),0,width),bottom=Math.Clamp(Math.Max(a.Y,b.Y),0,height);
        int x=(int)Math.Floor(left),y=(int)Math.Floor(top);
        return new Int32Rect(x,y,Math.Max(0,(int)Math.Ceiling(right)-x),Math.Max(0,(int)Math.Ceiling(bottom)-y));
    }
    internal static void ValidateRegion(int width,int height){
        if(width<3||height<3)throw new InvalidDataException("글자가 포함되도록 조금 더 넓게 선택하세요.");
        if((long)width*height>MaxPixels||width>12000||height>12000)throw new InvalidDataException("선택 영역이 큽니다. 800만 픽셀 이하로 나누어 선택하세요.");
    }
    internal static async Task<string> RecognizeAsync(BitmapSource source,CancellationToken cancellation=default){
        ValidateRegion(source.PixelWidth,source.PixelHeight);
        var snapshot=BitmapTools.Detach(source);
        await gate.WaitAsync(cancellation);
        try{return await Task.Run(()=>{
            cancellation.ThrowIfCancellationRequested();
            // Fixed installation path; no downloads, user-selected model paths or temporary image files.
            string data=Path.Combine(AppContext.BaseDirectory,"tessdata");
            foreach(var language in new[]{"kor","eng"})if(!File.Exists(Path.Combine(data,language+".traineddata")))throw new InvalidDataException("OCR 언어 파일이 없습니다. u캡처 설치파일로 다시 설치하세요.");
            BitmapSource input=snapshot;
            if((long)snapshot.PixelWidth*snapshot.PixelHeight<=MaxPixels/4&&snapshot.PixelWidth<=6000&&snapshot.PixelHeight<=6000){
                input=new TransformedBitmap(snapshot,new ScaleTransform(2,2));input.Freeze();
            }
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(input));
            using var stream=new MemoryStream();encoder.Save(stream);
            _ = nativeModules.Value;
            using var engine=new Engine(data,"kor+eng",EngineMode.LstmOnly);
            engine.SetVariable("user_defined_dpi",300);
            using var pixels=TesseractOCR.Pix.Image.LoadFromMemory(stream.ToArray());
            using var page=engine.Process(pixels,PageSegMode.SingleBlock);
            string result=OcrText.Normalize(page.Text??"");
            cancellation.ThrowIfCancellationRequested();
            return result;
        },cancellation);}finally{gate.Release();}
    }
}
