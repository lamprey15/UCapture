using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
namespace UCapture;
internal sealed class LauncherWindow : Wpf.Ui.Controls.FluentWindow
{
    internal Button MinimizeButton {get;}
    internal Button MaximizeButton {get;}
    internal Button CloseButton {get;}
    internal Button ExitButton {get;}
    readonly Border dragSurface;
    internal LauncherWindow(Action<CaptureMode> capture,Action recent,Action settings,Func<CaptureMode,string> shortcut,Action quit)
    {
        Title="u캡처";Icon=Brand.WindowIcon;Width=580;Height=330;MinWidth=560;MinHeight=320;ResizeMode=ResizeMode.CanResize;WindowStartupLocation=WindowStartupLocation.CenterScreen;
        WindowStyle=WindowStyle.None;ExtendsContentIntoTitleBar=true;
        FontFamily=Ui.AppFont;FontSize=14;Background=Brushes.White;
        var frame=new DockPanel();Content=frame;
        var chrome=new DockPanel{Height=44,Background=Brushes.White,Margin=new Thickness(8,4,8,0)};
        System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(chrome,true);
        DockPanel.SetDock(chrome,Dock.Top);frame.Children.Add(chrome);
        var windowButtons=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(windowButtons,Dock.Right);chrome.Children.Add(windowButtons);
        MinimizeButton=Ui.Add(windowButtons,"최소화",()=>WindowActions.Minimize(this));
        MinimizeButton.Content="−";MinimizeButton.Width=36;MinimizeButton.MinHeight=30;MinimizeButton.Padding=new Thickness(6);MinimizeButton.ToolTip="최소화";
        MaximizeButton=WindowActions.AddMaximize(windowButtons,this);
        CloseButton=Ui.Add(windowButtons,"닫기",Close);
        CloseButton.Content="×";CloseButton.Width=36;CloseButton.MinHeight=30;CloseButton.Padding=new Thickness(6);CloseButton.ToolTip="창만 닫기 · 단축키는 유지됩니다";
        var brand=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
        brand.Children.Add(new Image{Source=Brand.WindowIcon,Width=20,Height=20,Margin=new Thickness(4,0,9,0)});
        brand.Children.Add(new TextBlock{Text="u캡처",FontSize=16,FontWeight=FontWeights.SemiBold,VerticalAlignment=VerticalAlignment.Center});
        dragSurface=new Border{Name="LauncherDragSurface",Background=Brushes.Transparent,Child=brand,ToolTip="여기를 드래그해서 창을 옮기세요"};
        dragSurface.MouseLeftButtonDown+=(_,e)=>WindowActions.TitleMouseDown(this,e);
        chrome.Children.Add(dragSurface);
        var root=new StackPanel {Margin=new Thickness(12,6,12,12)};frame.Children.Add(root);
        root.Children.Add(new TextBlock{Text="새 캡처",FontSize=22,FontWeight=FontWeights.SemiBold,Margin=new Thickness(4,0,0,4)});
        root.Children.Add(new TextBlock{Text="창이 열린 뒤 단축키를 누르거나 아래에서 선택하세요.",Foreground=Ui.Muted,FontSize=14,Margin=new Thickness(4,0,0,12)});
        var modes=new UniformGrid {Columns=3};root.Children.Add(modes);
        foreach(var mode in Enum.GetValues<CaptureMode>())
        {
            var m=mode;var b=Ui.Tool(modes,MainWindow.ModeLabel(m),m==CaptureMode.Region?"region":m==CaptureMode.FullScreen?"full":"window",()=>capture(m),true);
            b.Height=112;b.Foreground=Ui.Accent;b.Background=new SolidColorBrush(Color.FromRgb(249,251,255));var body=(StackPanel)b.Content;
            var hint=new TextBlock {FontSize=13,Foreground=Ui.Muted,Margin=new Thickness(0,6,0,0),HorizontalAlignment=HorizontalAlignment.Center};body.Children.Add(hint);
            IsVisibleChanged+=(_,_)=>{if(IsVisible)hint.Text=shortcut(m);};
        }
        var bottom=new StackPanel {Orientation=Orientation.Horizontal,Margin=new Thickness(0,8,0,0)};root.Children.Add(bottom);
        Ui.Tool(bottom,"최근 캡처","history",recent);Ui.Tool(bottom,"단축키 설정","settings",settings);
        ExitButton=Ui.Tool(bottom,"프로그램 종료","exit",quit);ExitButton.Foreground=Brushes.Crimson;ExitButton.ToolTip="편집 내용을 보관하고 단축키를 해제한 뒤 종료";
        Closing+=(_,e)=>{e.Cancel=true;Hide();};
    }
    internal void RestoreAndShow()=>WindowActions.Restore(this);
    internal async Task ValidateControlsAsync()
    {
        if(!RuntimeOptions.IsSmokeTest)throw new InvalidOperationException("Validation only");
        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        Native.GetCursorPos(out var cursor);
        var handle=new System.Windows.Interop.WindowInteropHelper(this).Handle;
        if(!Native.GetWindowRect(handle,out var before))throw new InvalidOperationException("Cannot read launcher position");
        var point=dragSurface.PointToScreen(new Point(35,18));
        var motion=Task.Run(async()=>{
            try{
                await Task.Delay(350);
                for(int i=1;i<=8;i++){Native.SetCursorPos((int)point.X+i*5,(int)point.Y+i*3);await Task.Delay(60);}
            }finally{Native.MouseEvent(0x0004,0,0,0,UIntPtr.Zero);}
        });
        try{
            Native.SetCursorPos((int)point.X,(int)point.Y);Native.MouseEvent(0x0002,0,0,0,UIntPtr.Zero);
            await motion;await Task.Delay(150);
            if(!Native.GetWindowRect(handle,out var after)||(Math.Abs(after.Left-before.Left)<3&&Math.Abs(after.Top-before.Top)<3))throw new InvalidOperationException("Launcher mouse drag did not move the window");
        }finally{Native.MouseEvent(0x0004,0,0,0,UIntPtr.Zero);Native.SetCursorPos(cursor.X,cursor.Y);}
        var titlePoint=dragSurface.PointToScreen(new Point(35,18));
        await Task.Run(async()=>{
            Native.SetCursorPos((int)titlePoint.X,(int)titlePoint.Y);
            for(int click=0;click<2;click++){
                Native.MouseEvent(0x0002,0,0,0,UIntPtr.Zero);await Task.Delay(60);
                Native.MouseEvent(0x0004,0,0,0,UIntPtr.Zero);await Task.Delay(60);
            }
        });
        await Task.Delay(150);
        if(WindowState!=WindowState.Maximized)throw new InvalidOperationException("Launcher title double click did not maximize");
        MaximizeButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(WindowState!=WindowState.Normal)throw new InvalidOperationException("Launcher did not restore after double click");
        MaximizeButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(WindowState!=WindowState.Maximized)throw new InvalidOperationException("Launcher did not maximize");
        MinimizeButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        RestoreAndShow();if(WindowState!=WindowState.Maximized)throw new InvalidOperationException("Launcher lost maximized state");
        MaximizeButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(WindowState!=WindowState.Normal)throw new InvalidOperationException("Launcher did not restore size");
        MinimizeButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        if(WindowState!=WindowState.Minimized)throw new InvalidOperationException("Launcher did not minimize");
        RestoreAndShow();
        CloseButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(IsVisible)throw new InvalidOperationException("Launcher close did not hide the window");
        RestoreAndShow();
        if(!IsVisible||WindowState!=WindowState.Normal)throw new InvalidOperationException("Launcher did not restore");
    }
}
