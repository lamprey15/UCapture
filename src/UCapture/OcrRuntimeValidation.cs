using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace UCapture;
internal static class OcrRuntimeValidation {
    static BitmapSource Sample(string text){
        var visual=new DrawingVisual();
        using(var drawing=visual.RenderOpen()){
            drawing.DrawRectangle(Brushes.White,null,new Rect(0,0,1000,140));
            drawing.DrawText(new FormattedText(text,CultureInfo.GetCultureInfo("ko-KR"),FlowDirection.LeftToRight,new Typeface("Malgun Gothic"),40,Brushes.Black,1),new Point(25,35));
        }
        var image=new RenderTargetBitmap(1000,140,96,96,PixelFormats.Pbgra32);image.Render(visual);image.Freeze();return image;
    }
    internal static async Task RunAsync(Window owner,IDictionary<string,string> results){
        if(!RuntimeOptions.IsSmokeTest)throw new InvalidOperationException("Validation only");
        var english=await OcrService.RecognizeAsync(Sample("UCapture 12345"));
        if(!english.Contains("12345",StringComparison.Ordinal)||!english.Contains("capture",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("English synthetic OCR did not recognize the sample");
        results["LocalEnglishOcr"]="passed";
        var korean=await OcrService.RecognizeAsync(Sample("안녕하세요 업무 회의"));
        string compact=korean.Replace(" ","").Replace("\n","");
        if(!compact.Contains("안녕하세요",StringComparison.Ordinal)||!compact.Contains("회의",StringComparison.Ordinal))throw new InvalidOperationException("Korean synthetic OCR did not recognize the sample");
        results["LocalKoreanOcr"]="passed";
        var dialog=new OcrResultWindow{Owner=owner};dialog.Show();
        try{
            await dialog.RecognizeAsync(Sample("UCapture 12345"));
            if(!dialog.ResultText.Text.Contains("12345")||dialog.ResultText.IsReadOnly)throw new InvalidOperationException("OCR result was not editable");
            dialog.ResultText.Text="수정한 텍스트 12345";dialog.ResultText.Select(4,3);
            await dialog.CopyAsync();
            if(Clipboard.GetText()!="텍스트")throw new InvalidOperationException("Selected OCR text copy failed");
            results["OcrEditableResultAndSelectedCopy"]="passed";
            foreach(string format in new[]{"CanIncludeInClipboardHistory","CanUploadToCloudClipboard"}){
                var value=Clipboard.GetData(format);byte[]? bytes=value is MemoryStream stream?stream.ToArray():value as byte[];
                if(bytes==null||bytes.Length!=4||BitConverter.ToUInt32(bytes,0)!=0)throw new InvalidOperationException("OCR clipboard privacy flag missing");
            }
            results["OcrClipboardPrivacyFlags"]="passed";
            WindowActions.ToggleMaximize(dialog);if(dialog.WindowState!=WindowState.Maximized)throw new InvalidOperationException("OCR dialog maximize failed");
            WindowActions.Minimize(dialog);WindowActions.Restore(dialog);
            if(dialog.WindowState!=WindowState.Maximized)throw new InvalidOperationException("OCR dialog restore failed");
            WindowActions.ToggleMaximize(dialog);if(dialog.WindowState!=WindowState.Normal)throw new InvalidOperationException("OCR dialog size restore failed");
            results["OcrWindowMaximizeMinimizeRestore"]="passed";
        }finally{dialog.Close();}
    }
}
