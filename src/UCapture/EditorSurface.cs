using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
namespace UCapture;
public sealed class EditorSurface : UserControl {
    readonly Canvas canvas; readonly BitmapSource original; Action? refreshDpi; readonly Action<BitmapSource> cropped; readonly System.Collections.Generic.Stack<UIElement> redo=new(); bool dirty; public bool Dirty => dirty; public void MarkClean()=>dirty=false; readonly TextBlock status=new(); readonly TextBox text=new Wpf.Ui.Controls.TextBox{Name="DescriptionInput",PlaceholderText="설명 입력",FontSize=14,Width=160,Margin=new Thickness(4),ClearButtonEnabled=false};
    readonly ComboBox colors=new(){FontSize=14,Width=90,Margin=new Thickness(4)};
    readonly Slider size=new(){Minimum=1,Maximum=16,Value=3,Width=75,Margin=new Thickness(6)};
    static OcrResultWindow? ocrResult;
    string tool="사각형";Point start;UIElement? active;Polyline? pen;int number=1;
    public EditorSurface(BitmapSource image, Action<BitmapSource> cropped) {
        this.cropped=cropped; original=BitmapTools.Detach(image); Background=Ui.CanvasBackground; FontSize=14; UseLayoutRounding=true; SnapsToDevicePixels=true;
        var root=new DockPanel();Content=root;
        var ribbon=new StackPanel {Name="EditorToolbar",Background=Brushes.White};DockPanel.SetDock(ribbon,Dock.Top);root.Children.Add(ribbon);
        var commandRow=new DockPanel {Margin=new Thickness(10,6,10,2)};ribbon.Children.Add(commandRow);
        var topOptions=new StackPanel{Name="EditorTopOptions",Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
        commandRow.Children.Add(new ScrollViewer{Content=topOptions,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled});
        var properties=topOptions;topOptions.Children.Add(text);
        var secondRow=new DockPanel{Margin=new Thickness(10,2,10,8)};ribbon.Children.Add(secondRow);
        var actions=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(actions,Dock.Right);secondRow.Children.Add(actions);
        var options=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(options,Dock.Right);secondRow.Children.Add(options);
        var toolbar=new StackPanel{Orientation=Orientation.Horizontal};secondRow.Children.Add(new ScrollViewer{Content=toolbar,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled});
        var undo=Ui.Tool(topOptions,"되돌리기","되돌리기",Undo);undo.Content=Icons.Create("되돌리기",Ui.Accent,20,true);undo.Width=40;undo.Padding=new Thickness(8);
        var redoButton=Ui.Tool(topOptions,"다시 실행","다시 실행",Redo);redoButton.Content=Icons.Create("다시 실행",Ui.Accent,20,true);redoButton.Width=40;redoButton.Padding=new Thickness(8);
        var toolButtons=new System.Collections.Generic.Dictionary<string,Button>();
        void HighlightTool(){foreach(var pair in toolButtons){pair.Value.Background=pair.Key==tool?new SolidColorBrush(Color.FromRgb(229,237,255)):Brushes.White;pair.Value.Foreground=pair.Key==tool?Ui.Accent:Brushes.Black;}}
        foreach(var name in new[]{"텍스트 추출","사각형","화살표","펜","형광펜","텍스트","번호","가림","자르기"}) {var n=name;toolButtons[n]=Ui.Tool(toolbar,n,n,()=>{tool=n;status.Text=n+" 선택됨";HighlightTool();});if(n!="텍스트 추출")toolButtons[n].Content=Icons.Create(n,Ui.Accent,20,true);toolButtons[n].Width=n=="텍스트 추출"?120:40;toolButtons[n].FontSize=14;toolButtons[n].Padding=new Thickness(8);toolButtons[n].BorderThickness=new Thickness(0);}HighlightTool();
        colors.ItemsSource=new[]{"빨강","파랑","초록","검정","흰색"};colors.SelectedIndex=0;properties.Children.Add(new TextBlock{Text="색상",VerticalAlignment=VerticalAlignment.Center,Foreground=Ui.Muted});properties.Children.Add(colors);
        properties.Children.Add(new TextBlock{Text="두께",VerticalAlignment=VerticalAlignment.Center,Foreground=Ui.Muted,Margin=new Thickness(10,0,0,0)});properties.Children.Add(size);
        Ui.Tool(actions,"복사","복사",Copy);var saveButton=Ui.Tool(actions,"저장","저장",Save);Ui.Primary(saveButton);
        status.Text=$"{image.PixelWidth} × {image.PixelHeight} · 드래그해서 표시하세요. 가림은 불투명 검정으로 저장됩니다.";status.FontSize=12;status.Foreground=Ui.Muted;status.Margin=new Thickness(12,6,12,6);DockPanel.SetDock(status,Dock.Bottom);root.Children.Add(status);
        canvas=new Canvas {Name="CaptureCanvas",Width=image.PixelWidth,Height=image.PixelHeight,Background=Brushes.White,ClipToBounds=true};
        var preview=new System.Windows.Controls.Image {Source=original,Width=image.PixelWidth,Height=image.PixelHeight,Stretch=Stretch.Fill,SnapsToDevicePixels=true};
        RenderOptions.SetBitmapScalingMode(preview,BitmapScalingMode.NearestNeighbor);canvas.Children.Add(preview);
        var zoom=new ComboBox {Name="ImageZoom",Width=80,Margin=new Thickness(4),ItemsSource=new[]{"25%","50%","75%","100%","125%","150%","200%"},SelectedIndex=3};
        void ApplyZoom(){
            int index=zoom.SelectedIndex;if(index<0||index>=7)return;
            double factor=new[]{.25,.5,.75,1,1.25,1.5,2}[index];var dpi=VisualTreeHelper.GetDpi(this);
            canvas.LayoutTransform=new ScaleTransform(factor/dpi.DpiScaleX,factor/dpi.DpiScaleY);
        }
        zoom.SelectionChanged+=(_,_)=>ApplyZoom();Loaded+=(_,_)=>ApplyZoom();refreshDpi=ApplyZoom;options.Children.Add(zoom);
        // Closed selectors should not change tool properties when the user scrolls.
        foreach(var selector in new[]{zoom,colors})selector.PreviewMouseWheel+=(_,e)=>{if(!selector.IsDropDownOpen)e.Handled=true;};
        root.Children.Add(new ScrollViewer {Content=canvas,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new Thickness(24),HorizontalContentAlignment=HorizontalAlignment.Center,VerticalContentAlignment=VerticalAlignment.Center});
        canvas.MouseLeftButtonDown+=Down;canvas.MouseMove+=Move;canvas.MouseLeftButtonUp+=Up;
        PreviewKeyDown+=(_,e)=>{if(Keyboard.Modifiers==(ModifierKeys.Control|ModifierKeys.Shift)&&e.Key==Key.T){tool="텍스트 추출";status.Text="텍스트를 추출할 영역을 드래그하세요. Esc로 취소";HighlightTool();e.Handled=true;return;}if(Keyboard.Modifiers==ModifierKeys.Control && !text.IsKeyboardFocusWithin){if(e.Key==Key.Z){Undo();e.Handled=true;}if(e.Key==Key.Y){Redo();e.Handled=true;}if(e.Key==Key.C){Copy();e.Handled=true;}if(e.Key==Key.S){Save();e.Handled=true;}}if(e.Key==Key.Escape&&active!=null){canvas.Children.Remove(active);active=null;canvas.ReleaseMouseCapture();}};
    }
    protected override void OnDpiChanged(DpiScale oldDpi,DpiScale newDpi){base.OnDpiChanged(oldDpi,newDpi);refreshDpi?.Invoke();}
    Brush Ink=>colors.SelectedIndex switch {1=>Brushes.DodgerBlue,2=>Brushes.ForestGreen,3=>Brushes.Black,4=>Brushes.White,_=>Brushes.Crimson};
    void Down(object sender,MouseButtonEventArgs e) {
        if(tool=="텍스트"&&string.IsNullOrWhiteSpace(text.Text)){status.Text="위쪽 입력창에 설명을 입력하세요.";text.Focus();return;}
        start=Bounded(e.GetPosition(canvas)); if(tool!="텍스트 추출"){dirty=true;redo.Clear();}
        if(tool=="텍스트"||tool=="번호") {
            UIElement element=tool=="텍스트"?new TextBlock {Text=text.Text,Foreground=Ink,FontSize=22,FontWeight=FontWeights.Bold}:new Border {Background=Ink,CornerRadius=new CornerRadius(18),Width=36,Height=36,Child=new TextBlock {Text=(number++).ToString(),Foreground=Brushes.White,FontSize=20,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};
            Canvas.SetLeft(element,start.X);Canvas.SetTop(element,start.Y);element.IsHitTestVisible=false;canvas.Children.Add(element);return;
        }
        if(tool=="펜"||tool=="형광펜") {pen=new Polyline {Opacity=tool=="형광펜"?.35:1,Stroke=Ink,StrokeThickness=tool=="형광펜"?Math.Max(14,size.Value*4):size.Value,StrokeLineJoin=PenLineJoin.Round};pen.Points.Add(start);active=pen;}
        else if(tool=="화살표")active=new System.Windows.Shapes.Path {Stroke=Ink,StrokeThickness=size.Value,StrokeLineJoin=PenLineJoin.Round};
        else active=new Rectangle {Width=0,Height=0,Stroke=tool=="가림"?Brushes.Black:tool=="자르기"||tool=="텍스트 추출"?Brushes.DeepSkyBlue:Ink,StrokeThickness=tool=="텍스트 추출"?2:size.Value,Fill=tool=="가림"?Brushes.Black:Brushes.Transparent};
        if(active is Rectangle){Canvas.SetLeft(active,start.X);Canvas.SetTop(active,start.Y);}active.IsHitTestVisible=false;canvas.Children.Add(active);canvas.CaptureMouse();
    }
    Point Bounded(Point p)=>new(Math.Clamp(p.X,0,canvas.Width),Math.Clamp(p.Y,0,canvas.Height));
    void Move(object sender,MouseEventArgs e) {
        if(active==null)return;var end=Bounded(e.GetPosition(canvas));
        if(active is Polyline line){if(line.Points.Count==0||(end-line.Points[line.Points.Count-1]).Length>=1)line.Points.Add(end);return;}
        if(active is System.Windows.Shapes.Path path) {
            var angle=Math.Atan2(end.Y-start.Y,end.X-start.X);double length=14+size.Value;
            var g=new StreamGeometry();using(var c=g.Open()){c.BeginFigure(start,false,false);c.LineTo(end,true,false);c.BeginFigure(new Point(end.X-length*Math.Cos(angle-.5),end.Y-length*Math.Sin(angle-.5)),false,false);c.LineTo(end,true,false);c.LineTo(new Point(end.X-length*Math.Cos(angle+.5),end.Y-length*Math.Sin(angle+.5)),true,false);}path.Data=g;return;
        }
        if(active is Rectangle r){Canvas.SetLeft(r,Math.Min(start.X,end.X));Canvas.SetTop(r,Math.Min(start.Y,end.Y));r.Width=Math.Abs(end.X-start.X);r.Height=Math.Abs(end.Y-start.Y);}
    }
    void Up(object sender,MouseButtonEventArgs e) {
        if(active==null)return;Move(sender,e);canvas.ReleaseMouseCapture();
        if(tool=="텍스트 추출"&&active is Rectangle selection){
            canvas.Children.Remove(selection);active=null;pen=null;
            var region=OcrService.Selection(start,Bounded(e.GetPosition(canvas)),(int)canvas.Width,(int)canvas.Height);
            try{
                var selected=PrepareOcrSelection(region);
                ocrResult?.Close();ocrResult=new OcrResultWindow{Owner=Window.GetWindow(this)};ocrResult.Show();
                _ = ocrResult.RecognizeAsync(selected);status.Text="선택 영역을 추출합니다. 결과창에서 확인 후 복사하세요.";
            }catch(Exception ex){status.Text=ex is InvalidDataException?ex.Message:"텍스트 추출을 준비하지 못했습니다. 다시 선택하세요.";System.Diagnostics.Trace.WriteLine(ex);}
            return;
        }
        if(tool=="자르기"&&active is Rectangle r) {
            canvas.Children.Remove(r);int x=(int)Canvas.GetLeft(r),y=(int)Canvas.GetTop(r),w=(int)r.Width,h=(int)r.Height;
            if(w>1&&h>1){var cropped=new CroppedBitmap(Render(),new Int32Rect(x,y,Math.Min(w,(int)canvas.Width-x),Math.Min(h,(int)canvas.Height-y)));this.cropped(BitmapTools.Detach(cropped));}
        }
        active=null;pen=null;
    }
    internal BitmapSource PrepareOcrSelection(Int32Rect region){OcrService.ValidateRegion(region.Width,region.Height);return BitmapTools.Detach(new CroppedBitmap(Render(),region));}
    void Undo(){if(active!=null){canvas.ReleaseMouseCapture();canvas.Children.Remove(active);active=null;return;}if(canvas.Children.Count>1){var last=canvas.Children[canvas.Children.Count-1];redo.Push(last);canvas.Children.Remove(last);dirty=true;}}
    void Redo(){if(redo.Count>0){canvas.Children.Add(redo.Pop());dirty=true;}}

    public BitmapSource Render(){
        if(canvas.Children.Count==1)return original;
        // Compose from document elements, independently of viewport clipping and zoom.
        var visual=new DrawingVisual();RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.NearestNeighbor);
        using(var dc=visual.RenderOpen()) {
            dc.PushClip(new RectangleGeometry(new Rect(0,0,canvas.Width,canvas.Height)));
            dc.DrawRectangle(Brushes.White,null,new Rect(0,0,canvas.Width,canvas.Height));
            foreach(UIElement element in canvas.Children) {
                if(tool=="텍스트 추출"&&element==active)continue;
                double x=Canvas.GetLeft(element),y=Canvas.GetTop(element);
                if(double.IsNaN(x))x=0;if(double.IsNaN(y))y=0;
                dc.PushTransform(new TranslateTransform(x,y));dc.PushOpacity(element.Opacity);
                if(element is System.Windows.Controls.Image image)dc.DrawImage(image.Source,new Rect(0,0,image.Width,image.Height));
                else if(element is Rectangle rect)dc.DrawRectangle(rect.Fill,rect.Stroke==null?null:new Pen(rect.Stroke,rect.StrokeThickness),new Rect(0,0,rect.Width,rect.Height));
                else if(element is Polyline line && line.Points.Count>1) {
                    var geometry=new StreamGeometry();using(var c=geometry.Open()){c.BeginFigure(line.Points[0],false,false);for(int i=1;i<line.Points.Count;i++)c.LineTo(line.Points[i],true,false);}
                    dc.DrawGeometry(null,new Pen(line.Stroke,line.StrokeThickness){LineJoin=line.StrokeLineJoin},geometry);
                }
                else if(element is System.Windows.Shapes.Path path)dc.DrawGeometry(path.Fill,new Pen(path.Stroke,path.StrokeThickness){LineJoin=path.StrokeLineJoin},path.Data);
                else if(element is TextBlock label)DrawText(dc,label,new Point(0,0));
                else if(element is Border badge && badge.Child is TextBlock caption) {
                    dc.DrawRoundedRectangle(badge.Background,null,new Rect(0,0,badge.Width,badge.Height),badge.CornerRadius.TopLeft,badge.CornerRadius.TopLeft);
                    var formatted=FormatText(caption);dc.DrawText(formatted,new Point((badge.Width-formatted.Width)/2,(badge.Height-formatted.Height)/2));
                }
                dc.Pop();dc.Pop();
            }
            dc.Pop();
        }
        var bmp=new RenderTargetBitmap((int)canvas.Width,(int)canvas.Height,96,96,PixelFormats.Pbgra32);bmp.Render(visual);bmp.Freeze();return bmp;
    }
    static FormattedText FormatText(TextBlock label)=>new(label.Text,System.Globalization.CultureInfo.CurrentCulture,label.FlowDirection,new Typeface(label.FontFamily,label.FontStyle,label.FontWeight,label.FontStretch),label.FontSize,label.Foreground,1);
    static void DrawText(DrawingContext dc,TextBlock label,Point position)=>dc.DrawText(FormatText(label),position);

    async void Copy(){try{await BitmapTools.CopyAsync(Render());status.Text="클립보드에 복사했습니다. Ctrl+V로 붙여넣으세요.";}catch(Exception ex){status.Text="복사하지 못했습니다. 잠시 후 다시 시도하세요.";System.Diagnostics.Trace.WriteLine(ex);}}
    void Save(){var dialog=new Microsoft.Win32.SaveFileDialog {Filter="PNG 이미지|*.png|JPEG 이미지|*.jpg",FileName="Capture_"+DateTime.Now.ToString("yyyyMMdd_HHmmss"),InitialDirectory=Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)};if(dialog.ShowDialog()!=true)return;try{BitmapTools.WriteImage(Render(),dialog.FileName,dialog.FilterIndex==2);status.Text="저장됨: "+dialog.FileName;}catch(Exception ex){status.Text="저장하지 못했습니다. 저장 위치와 권한을 확인하세요.";System.Diagnostics.Trace.WriteLine(ex);}}
}
