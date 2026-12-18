using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using UCapture;
using Drawing=System.Drawing;
internal static class SmokeTests {
    static void Check(bool value,string message){if(!value)throw new Exception(message);Console.WriteLine("PASS "+message);}
    [STAThread] static int Main(){
        string directory=Path.Combine(Path.GetTempPath(),"UCapture-test-"+Guid.NewGuid().ToString("N"));
        Window? host=null;Application? application=null;
        try {
            application=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};Ui.Initialize(application);System.Threading.SynchronizationContext.SetSynchronizationContext(null);
            Check(!Native.TryCaptureHotkey(0x020A,new IntPtr(long.MaxValue),out _),"64 bit wheel message does not overflow or trigger capture");
            Check(!Native.TryCaptureHotkey(0x312,new IntPtr(long.MaxValue),out _),"invalid 64 bit hotkey identifier is ignored");
            Check(Native.TryCaptureHotkey(0x312,new IntPtr(101),out var mode)&&mode==CaptureMode.FullScreen,"valid hotkey still routes to capture mode");
            Check(Native.ResultWindowSize(10,10,new Drawing.Size(1920,1080),1,1)==new Drawing.Size(1000,540),"tiny capture retains usable minimum result window");
            var fit=Native.ResultWindowSize(8000,6000,new Drawing.Size(1920,1080),1.5,1.5);Check(fit.Width<=1920&&fit.Height<=1080,"large capture window fits monitor work area");
            Check(CaptureGeometry.Selection(20,30,-50,-60,new Drawing.Rectangle(-1920,-1080,3840,2160))==new Drawing.Rectangle(-50,-60,70,90),"reverse drag across negative monitor coordinates");
            Check(CaptureGeometry.Selection(-3000,-3000,4000,4000,new Drawing.Rectangle(-1920,0,3840,1080))==new Drawing.Rectangle(-1920,0,3840,1080),"selection clipped to virtual desktop");
            Check(HotkeyManager.Validate(HotkeySpec.Defaults())==null,"default keys valid");
            Check(HotkeySpec.Defaults().All(s=>s.Modifiers==7),"defaults avoid Windows Ctrl Shift number view shortcuts");
            var legacy=HotkeySpec.Defaults().Select(s=>s with{Modifiers=6}).ToArray();
            Check(HotkeyManager.NormalizeStored(legacy).All(s=>s.Modifiers==7),"legacy defaults migrate to safer combination");
            var custom=HotkeySpec.Defaults().Select(s=>s with{Modifiers=6,VirtualKey=0x70+(int)s.Mode}).ToArray();
            Check(HotkeyManager.NormalizeStored(custom).SequenceEqual(custom),"valid user custom shortcuts are preserved");
            foreach(var key in new[]{new HotkeySpec(CaptureMode.Region,6,0x32),new HotkeySpec(CaptureMode.Region,8,0x4C),new HotkeySpec(CaptureMode.Region,1,0x73),new HotkeySpec(CaptureMode.Region,3,0x2E)}){
                var forbidden=HotkeySpec.Defaults();forbidden[0]=key;
                Check(HotkeyManager.Validate(forbidden)!=null,"Windows reserved shortcut is rejected: "+key);
            }
            Check(HotkeyManager.Validate(new HotkeySpec[]{null!,null!,null!})!=null,"corrupt key entries rejected without startup crash");
            var duplicate=HotkeySpec.Defaults();duplicate[1]=duplicate[1] with{VirtualKey=duplicate[0].VirtualKey};Check(HotkeyManager.Validate(duplicate)!=null,"duplicate keys rejected");
            var plain=HotkeySpec.Defaults();plain[0]=plain[0] with{Modifiers=0,VirtualKey=65};Check(HotkeyManager.Validate(plain)!=null,"unmodified typing keys rejected");
            var defaults=HotkeySpec.Defaults();defaults[0]=defaults[0] with{Modifiers=0,VirtualKey=0x2C};Check(HotkeyManager.Validate(defaults)==null,"PrintScreen allowed");
            byte[] pixels=new byte[400*300*4];for(int i=0;i<pixels.Length;i+=4){pixels[i+2]=255;pixels[i+3]=255;}
            var image=BitmapSource.Create(400,300,96,96,PixelFormats.Bgra32,null,pixels,1600);image.Freeze();
            var store=new HistoryStore(directory);
            for(int i=0;i<35;i++)store.AddAsync(image).GetAwaiter().GetResult();
            Check(store.Entries.Count==30&&Directory.GetFiles(directory,"*.png").Length==30,"35 captures retain exactly latest 30 files and entries");
            store.Entries[0].IsChecked=true;store.Entries[1].IsChecked=true;
            string exports=Path.Combine(directory,"exports");var batch=store.ExportCheckedAsync(exports).GetAwaiter().GetResult();
            Check(batch.Saved==2&&batch.Failed==0&&Directory.GetFiles(exports).Length==2,"batch export saves only checked captures");
            string originalExport=Path.Combine(exports,Path.GetFileName(store.Entries[0].Path));Check(File.ReadAllBytes(originalExport).SequenceEqual(File.ReadAllBytes(store.Entries[0].Path)),"batch export retains original PNG bytes");
            var repeat=store.ExportCheckedAsync(exports).GetAwaiter().GetResult();Check(repeat.Saved==2&&Directory.GetFiles(exports).Length==4,"repeated export does not overwrite existing files");
            using(var lockedSource=File.Open(store.Entries[0].Path,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
                var partial=store.ExportCheckedAsync(exports).GetAwaiter().GetResult();Check(partial.Saved==1&&partial.Failed==1,"batch export reports partial failure and continues");
            }
            var latest=store.Entries[0];Check(latest.Thumbnail.PixelWidth<=200,"thumbnails limited to 200 pixels wide");
            var restored=new HistoryStore(directory);restored.LoadAsync().GetAwaiter().GetResult();Check(restored.Entries.Count==30&&restored.Entries[0].Id==latest.Id,"restart restores newest-first history");
            var detached=BitmapTools.Detach(new CroppedBitmap(image,new Int32Rect(10,20,30,40)));Check(detached.PixelWidth==30&&detached.PixelHeight==40&&detached.DpiX==96,"cropped bitmap detached and normalized");
            var editor=new EditorSurface(image,_=>{});
            host=new Window{Content=editor,Width=900,Height=700,ShowInTaskbar=false,Title="uCapture export validation"};host.Show();host.UpdateLayout();
            host.Dispatcher.Invoke(()=>{},System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            System.Threading.SynchronizationContext.SetSynchronizationContext(null);
            Check(OcrService.Selection(new Point(120.8,90.4),new Point(-10,-5),400,300)==new Int32Rect(0,0,121,91),"OCR reverse drag clamps to image and retains edge pixels");
            bool small=false;try{OcrService.ValidateRegion(1,1);}catch(InvalidDataException){small=true;}Check(small,"OCR rejects tiny selections");
            bool huge=false;try{OcrService.ValidateRegion(int.MaxValue,int.MaxValue);}catch(InvalidDataException){huge=true;}Check(huge,"OCR region limit uses overflow safe arithmetic");
            Check(OcrText.Normalize("  가\r\n나\r다  ")=="가\n나\n다","OCR text preserves normalized line breaks");
            Check(OcrText.JoinLines(" 첫 줄\r\n\r\n 둘째 줄 ")=="첫 줄 둘째 줄","OCR join lines removes empty lines and preserves words");
            FindButton(editor,"텍스트 추출").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Check(!editor.Dirty,"selecting OCR tool leaves the image unmodified");
            Check(editor.IsVisible,"editor is hosted in a visible Windows surface");
            var toolbarRows=Find<StackPanel>(editor,p=>p.Name=="EditorToolbar");Check(toolbarRows.Children.Count==2,"editor toolbar stays in two fixed rows");
            var topOptions=Find<StackPanel>(editor,p=>p.Name=="EditorTopOptions");
            Check(Find<TextBox>(topOptions,p=>p.Name=="DescriptionInput") is Wpf.Ui.Controls.TextBox,"description input uses real WPF UI control in top row");
            Check(FindButton(topOptions,"되돌리기") is Wpf.Ui.Controls.Button&&FindButton(topOptions,"다시 실행") is Wpf.Ui.Controls.Button,"undo and redo use Fluent controls in top row");
            var zoom=Find<ComboBox>(editor,c=>c.Name=="ImageZoom");
            zoom.SelectedIndex=-1;zoom.SelectedIndex=3;
            Check(editor.Render().PixelWidth==400,"empty zoom selection recovers without exception");
            var wheel=new System.Windows.Input.MouseWheelEventArgs(System.Windows.Input.Mouse.PrimaryDevice,Environment.TickCount,120){RoutedEvent=System.Windows.Input.Mouse.PreviewMouseWheelEvent};
            zoom.RaiseEvent(wheel);Check(wheel.Handled&&zoom.SelectedIndex==3,"wheel on closed zoom selector is consumed without changing scale");
            var dpi=VisualTreeHelper.GetDpi(editor);var scale=(ScaleTransform)Find<Canvas>(editor,c=>c.Name=="CaptureCanvas").LayoutTransform;
            Check(Math.Abs(scale.ScaleX*dpi.DpiScaleX-1)<.00001,"100 percent preview maps source pixels to device pixels");
            byte[] detail=new byte[127*83*4];new Random(42).NextBytes(detail);for(int i=3;i<detail.Length;i+=4)detail[i]=255;
            var detailed=BitmapSource.Create(127,83,144,144,PixelFormats.Bgra32,null,detail,127*4);detailed.Freeze();
            var detailEditor=new EditorSurface(detailed,_=>{});var detailOutput=detailEditor.Render();
            byte[] exported=new byte[detail.Length];detailOutput.CopyPixels(exported,127*4,0);
            Check(detail.SequenceEqual(exported),"unedited high detail capture preserves every source pixel");
            string lossless=Path.Combine(directory,"quality-check.png");BitmapTools.WriteImage(detailOutput,lossless);var reloaded=BitmapTools.Load(lossless);reloaded.CopyPixels(exported,127*4,0);
            Check(detail.SequenceEqual(exported),"PNG round trip preserves original pixels without compression loss");File.Delete(lossless);
            var canvas=Find<Canvas>(editor,c=>c.Name=="CaptureCanvas");canvas.LayoutTransform=new ScaleTransform(.5,.5);editor.UpdateLayout();
            var mask=new System.Windows.Shapes.Rectangle{Width=40,Height=40,Fill=Brushes.Black,IsHitTestVisible=false};Canvas.SetLeft(mask,20);Canvas.SetTop(mask,20);canvas.Children.Add(mask);
            var selectedOcr=editor.PrepareOcrSelection(new Int32Rect(20,20,40,40));Check(Pixel(selectedOcr,10,10).Take(3).All(b=>b==0),"OCR sees flattened opaque masks instead of hidden original pixels");
            var output=editor.Render();Check(output.PixelWidth==400&&output.PixelHeight==300,"zoom does not change exported resolution");
            var masked=Pixel(output,30,30);var background=Pixel(output,200,200);
            Console.WriteLine("Export pixel diagnostics: mask="+string.Join(",",masked)+" background="+string.Join(",",background));
            Check(masked.Take(3).All(b=>b==0)&&masked[3]==255&&background[2]==255&&background[3]==255,"flattened export includes opaque mask and preserves background");
            FindButton(editor,"되돌리기").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Check(Pixel(editor.Render(),30,30)[2]==255,"undo removes mask from export");
            FindButton(editor,"다시 실행").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Check(Pixel(editor.Render(),30,30).Take(3).All(b=>b==0),"redo restores mask in export");
            store.UpdateAsync(latest,output).GetAwaiter().GetResult();Check(Pixel(BitmapTools.Load(latest.Path),30,30).Take(3).All(b=>b==0),"edited history persists flattened pixels");
            File.WriteAllText(Path.Combine(directory,"ZZZZ_corrupt.png"),"invalid image");var corrupt=new HistoryStore(directory);corrupt.LoadAsync().GetAwaiter().GetResult();Check(corrupt.Entries.Count==30,"corrupt history does not block valid captures");
            File.WriteAllText(Path.Combine(directory,"interrupted.png.tmp"),"partial capture");
            File.WriteAllText(Path.Combine(directory,"keep.txt"),"unrelated file");
            string locked=Path.Combine(directory,"ZZZZ_corrupt.png");
            using(var file=File.Open(locked,FileMode.Open,FileAccess.Read,FileShare.Read)){
                bool failed=false;try{store.ClearAsync().GetAwaiter().GetResult();}catch(AggregateException){failed=true;}
                Check(failed&&File.Exists(locked),"locked history deletion reports failure instead of claiming success");
            }
            store.ClearAsync().GetAwaiter().GetResult();Check(store.Entries.Count==0&&Directory.GetFiles(directory,"*.png").Length==0&&Directory.GetFiles(directory,"*.png.tmp").Length==0,"clear removes corrupt and interrupted captures");
            Check(File.Exists(Path.Combine(directory,"keep.txt")),"clear preserves unrelated files");
            Check(Directory.GetFiles(exports).Length==5,"clearing cache does not delete exported copies");
            bool largeRejected=false;try{BitmapTools.ValidateDimensions(100000,100000);}catch(InvalidDataException){largeRejected=true;}Check(largeRejected,"oversized image is rejected before allocating pixels");
            BitmapTools.CopyAsync(image).GetAwaiter().GetResult();Check(Clipboard.ContainsImage(),"private clipboard retains image paste support");
            foreach(string format in new[]{"CanIncludeInClipboardHistory","CanUploadToCloudClipboard"}){
                var value=Clipboard.GetData(format);byte[]? bytes=value is MemoryStream stream?stream.ToArray():value as byte[];
                Check(bytes!=null&&bytes.Length==4&&BitConverter.ToUInt32(bytes,0)==0,"clipboard opt out flag: "+format);
            }
            BitmapTools.CopyTextAsync("로컬 OCR 123").GetAwaiter().GetResult();Check(Clipboard.GetText()=="로컬 OCR 123","OCR text copies as Unicode");
            foreach(string format in new[]{"CanIncludeInClipboardHistory","CanUploadToCloudClipboard"}){
                var value=Clipboard.GetData(format);byte[]? bytes=value is MemoryStream stream?stream.ToArray():value as byte[];
                Check(bytes!=null&&bytes.Length==4&&BitConverter.ToUInt32(bytes,0)==0,"OCR clipboard opt out flag: "+format);
            }
            Console.WriteLine("All smoke tests passed.");return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}finally{host?.Close();application?.Shutdown();if(Directory.Exists(directory))Directory.Delete(directory,true);}
    }
    static byte[] Pixel(BitmapSource image,int x,int y){var c=new FormatConvertedBitmap(image,PixelFormats.Bgra32,null,0);byte[] p=new byte[4];c.CopyPixels(new Int32Rect(x,y,1,1),p,4,0);return p;}
    static T Find<T>(DependencyObject root,Func<T,bool>? predicate=null) where T:DependencyObject {if(root is T value&&(predicate==null||predicate(value)))return value;for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++){try{return Find<T>(VisualTreeHelper.GetChild(root,i),predicate);}catch(InvalidOperationException){}}throw new InvalidOperationException(typeof(T).Name);}
    static Button FindButton(DependencyObject root,string label){if(root is Button b&&(Equals(b.Content,label)||System.Windows.Automation.AutomationProperties.GetName(b)==label))return b;for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++){try{return FindButton(VisualTreeHelper.GetChild(root,i),label);}catch(InvalidOperationException){}}throw new InvalidOperationException(label);}
}
