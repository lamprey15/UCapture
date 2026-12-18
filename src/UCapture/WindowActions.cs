using System;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
namespace UCapture;
internal static class WindowActions {
    sealed class State { internal WindowState Previous=WindowState.Normal; }
    static readonly ConditionalWeakTable<Window,State> states=new();
    internal static void Minimize(Window window){states.GetOrCreateValue(window).Previous=window.WindowState;window.WindowState=WindowState.Minimized;}
    internal static void Restore(Window window){if(window.WindowState==WindowState.Minimized)window.WindowState=states.GetOrCreateValue(window).Previous;window.Show();window.Activate();}
    internal static void ToggleMaximize(Window window){if(window.WindowState==WindowState.Minimized)Restore(window);window.WindowState=window.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;}
    internal static Button AddMaximize(Panel parent,Window window){
        var button=Ui.Add(parent,"최대화",()=>ToggleMaximize(window));button.Width=36;button.Padding=new Thickness(6);
        void Refresh(){button.Content=window.WindowState==WindowState.Maximized?"❐":"□";button.ToolTip=window.WindowState==WindowState.Maximized?"이전 크기로 복원":"최대화";}
        window.StateChanged+=(_,_)=>Refresh();Refresh();return button;
    }
    internal static void TitleMouseDown(Window window,MouseButtonEventArgs e){
        if(e.ChangedButton!=MouseButton.Left)return;
        if(e.ClickCount==2){ToggleMaximize(window);e.Handled=true;}
        else if(e.ButtonState==MouseButtonState.Pressed&&Mouse.LeftButton==MouseButtonState.Pressed){e.Handled=true;window.DragMove();}
    }
}
