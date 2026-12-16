using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
namespace UCapture;
internal sealed class SettingsWindow : Wpf.Ui.Controls.FluentWindow {
    readonly Dictionary<CaptureMode,HotkeySpec> specs;
    internal SettingsWindow(HotkeyManager manager){
        FontFamily=Ui.AppFont;FontSize=14;Title="단축키 설정";Width=480;Height=355;ResizeMode=ResizeMode.NoResize;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        specs=(manager.Current.Length==3?manager.Current:HotkeySpec.Defaults()).ToDictionary(s=>s.Mode);
        var panel=new StackPanel{Margin=new Thickness(24)};Content=panel;
        panel.Children.Add(new TextBlock{Text="사용할 키 조합을 직접 눌러주세요",FontSize=19,FontWeight=FontWeights.Bold,Margin=new Thickness(0,0,0,14)});
        foreach(var mode in Enum.GetValues<CaptureMode>()){
            var row=new DockPanel{Margin=new Thickness(0,5,0,5)};panel.Children.Add(row);
            row.Children.Add(new TextBlock{Text=MainWindow.ModeLabel(mode),Width=110,VerticalAlignment=VerticalAlignment.Center});
            var box=new Wpf.Ui.Controls.TextBox{ClearButtonEnabled=false,Text=specs[mode].ToString(),IsReadOnly=true,Padding=new Thickness(8)};row.Children.Add(box);
            box.PreviewKeyDown+=(_,e)=>{e.Handled=true;var key=e.Key==Key.System?e.SystemKey:e.Key;
                if(key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin or Key.Tab)return;
                if(key==Key.Escape){Close();return;}
                var mods=Keyboard.Modifiers;uint mask=0;if(mods.HasFlag(ModifierKeys.Alt))mask|=1;if(mods.HasFlag(ModifierKeys.Control))mask|=2;if(mods.HasFlag(ModifierKeys.Shift))mask|=4;if(mods.HasFlag(ModifierKeys.Windows))mask|=8;
                specs[mode]=new(mode,mask,KeyInterop.VirtualKeyFromKey(key));box.Text=specs[mode].ToString();
            };
        }
        panel.Children.Add(new TextBlock{Text="중복·다른 앱과의 충돌을 검사합니다. Esc: 닫기\n영역 단축키는 즉시 드래그 화면을 엽니다.",Margin=new Thickness(0,12,0,8)});
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};panel.Children.Add(buttons);
        Ui.Add(buttons,"저장",()=>{if(manager.Apply(Enum.GetValues<CaptureMode>().Select(m=>specs[m]).ToArray(),true,out var error)){DialogResult=true;}else MessageBox.Show(this,error,"단축키 설정");});
        Ui.Add(buttons,"취소",Close);
    }
}
