using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Drawing=System.Drawing;
namespace UCapture;
internal sealed class SelectionWindow : Window {
    readonly Drawing.Rectangle bounds;readonly BitmapSource image;readonly CaptureMode mode;readonly List<WindowTarget> targets;
    readonly Canvas canvas=new(){Background=Brushes.Transparent};
    readonly Rectangle selection=new(){Stroke=Brushes.DeepSkyBlue,StrokeThickness=2,Fill=Brushes.Transparent,IsHitTestVisible=false};
    readonly TextBlock info=new(){Foreground=Brushes.White,Background=Brushes.Black,Padding=new Thickness(12),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,20,0,0),IsHitTestVisible=false};
    Drawing.Point start;Drawing.Rectangle selected;bool dragging;
    internal BitmapSource? Result {get;private set;}
    internal SelectionWindow(BitmapSource image,Drawing.Rectangle bounds,CaptureMode mode,List<WindowTarget> targets){
        this.image=image;this.bounds=bounds;this.mode=mode;this.targets=targets;
        WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;ShowInTaskbar=false;Topmost=true;Cursor=Cursors.Cross;
        Left=bounds.Left;Top=bounds.Top;Width=bounds.Width;Height=bounds.Height;Background=Brushes.Black;
        var root=new Grid();Content=root;
        root.Children.Add(new System.Windows.Controls.Image{Source=image,Stretch=Stretch.Fill,IsHitTestVisible=false});
        root.Children.Add(new Rectangle{Fill=new SolidColorBrush(Color.FromArgb(85,0,0,0)),IsHitTestVisible=false});
        root.Children.Add(canvas);canvas.Children.Add(selection);root.Children.Add(info);
        info.Text=mode==CaptureMode.Window?"창을 가리킨 뒤 클릭하여 캡처 · Esc 취소":"드래그하여 영역 선택 · Esc 취소";
        SourceInitialized+=(_,_)=>Native.SetWindowPos(new WindowInteropHelper(this).Handle,new IntPtr(-1),bounds.X,bounds.Y,bounds.Width,bounds.Height,0x0040);
        Loaded+=(_,_)=>{Native.SetWindowPos(new WindowInteropHelper(this).Handle,new IntPtr(-1),bounds.X,bounds.Y,bounds.Width,bounds.Height,0x0040);Activate();UpdateWindowTarget();};
        KeyDown+=(_,e)=>{if(e.Key==Key.Escape)DialogResult=false;};
        MouseRightButtonDown+=(_,_)=>DialogResult=false;
        canvas.MouseLeftButtonDown+=(_,_)=>{
            var point=CursorPoint();
            if(mode==CaptureMode.Window){UpdateWindowTarget();Complete();return;}
            start=point;dragging=true;selected=Drawing.Rectangle.Empty;selection.Width=0;selection.Height=0;canvas.CaptureMouse();
        };
        canvas.MouseMove+=(_,_)=>{
            if(mode==CaptureMode.Window){UpdateWindowTarget();return;}
            if(!dragging)return;var end=CursorPoint();selected=CaptureGeometry.Selection(start.X,start.Y,end.X,end.Y,bounds);Paint();
        };
        canvas.MouseLeftButtonUp+=(_,_)=>{
            if(!dragging)return;var end=CursorPoint();selected=CaptureGeometry.Selection(start.X,start.Y,end.X,end.Y,bounds);
            dragging=false;canvas.ReleaseMouseCapture();Complete();
        };
    }
    static Drawing.Point CursorPoint(){Native.GetCursorPos(out var p);return new(p.X,p.Y);}
    void UpdateWindowTarget(){
        if(mode!=CaptureMode.Window)return;var point=CursorPoint();var target=targets.FirstOrDefault(t=>t.Bounds.Contains(point));
        selected=target==null?Drawing.Rectangle.Empty:Drawing.Rectangle.Intersect(bounds,target.Bounds);Paint();
    }
    void Paint(){
        double sx=canvas.ActualWidth/bounds.Width,sy=canvas.ActualHeight/bounds.Height;
        Canvas.SetLeft(selection,(selected.Left-bounds.Left)*sx);Canvas.SetTop(selection,(selected.Top-bounds.Top)*sy);
        selection.Width=Math.Max(0,selected.Width*sx);selection.Height=Math.Max(0,selected.Height*sy);
        info.Text=$"{(mode==CaptureMode.Window?"클릭하여 창 캡처":"드래그하여 영역 선택")} · {selected.Width} × {selected.Height} px · Esc 취소";
    }
    void Complete(){
        if(selected.Width<2||selected.Height<2)return;
        var crop=new CroppedBitmap(image,new Int32Rect(selected.X-bounds.X,selected.Y-bounds.Y,selected.Width,selected.Height));
        Result=BitmapTools.Detach(crop);DialogResult=true;
    }
}
