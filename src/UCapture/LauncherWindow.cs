using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
namespace UCapture;
internal sealed class LauncherWindow : Wpf.Ui.Controls.FluentWindow
{
    internal LauncherWindow(Action<CaptureMode> capture,Action recent,Action settings,Func<CaptureMode,string> shortcut)
    {
        Title="u캡처";Icon=Brand.WindowIcon;Width=560;Height=315;ResizeMode=ResizeMode.NoResize;WindowStartupLocation=WindowStartupLocation.CenterScreen;
        FontFamily=Ui.AppFont;FontSize=14;Background=Brushes.White;
        var root=new StackPanel {Margin=new Thickness(12)};Content=root;

        root.Children.Add(new TextBlock{Text="새 캡처",FontSize=22,FontWeight=FontWeights.SemiBold,Margin=new Thickness(4,0,0,4)});
        root.Children.Add(new TextBlock{Text="영역을 선택하거나 단축키로 바로 시작하세요.",Foreground=Ui.Muted,FontSize=14,Margin=new Thickness(4,0,0,12)});
        var modes=new UniformGrid {Columns=3};root.Children.Add(modes);
        foreach(var mode in Enum.GetValues<CaptureMode>())
        {
            var m=mode;var b=Ui.Tool(modes,MainWindow.ModeLabel(m),m==CaptureMode.Region?"region":m==CaptureMode.FullScreen?"full":"window",()=>capture(m),true);
            b.Height=120;b.Foreground=Ui.Accent;b.Background=new SolidColorBrush(Color.FromRgb(249,251,255));var body=(StackPanel)b.Content;var hint=new TextBlock {FontSize=14,Foreground=Ui.Muted,Margin=new Thickness(0,6,0,0),HorizontalAlignment=HorizontalAlignment.Center};body.Children.Add(hint);
            IsVisibleChanged+=(_,_)=>{if(IsVisible)hint.Text=shortcut(m);};
        }
        var bottom=new DockPanel {Margin=new Thickness(0,8,0,0)};root.Children.Add(bottom);
        Ui.Tool(bottom,"최근 캡처","history",recent);Ui.Tool(bottom,"단축키 설정","settings",settings);
        Closing+=(_,e)=>{e.Cancel=true;Hide();};
    }
}
