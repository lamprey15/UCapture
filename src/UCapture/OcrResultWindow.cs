using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace UCapture;
internal sealed class OcrResultWindow : Wpf.Ui.Controls.FluentWindow {
    internal readonly TextBox ResultText=new(){Name="OcrResultText",AcceptsReturn=true,AcceptsTab=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,FontSize=16,Padding=new Thickness(12),IsReadOnly=true};
    readonly TextBlock status=new(){Text="PC에서 텍스트를 인식하는 중…",TextWrapping=TextWrapping.Wrap,Foreground=Ui.Muted,Margin=new Thickness(12)};
    readonly StackPanel actions=new(){Orientation=Orientation.Horizontal,IsEnabled=false};
    readonly CancellationTokenSource cancellation=new();
    bool closed;
    internal OcrResultWindow(){
        Title="u캡처 · 텍스트 추출";Width=640;Height=460;MinWidth=460;MinHeight=300;FontFamily=Ui.AppFont;FontSize=14;Background=Brushes.White;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        WindowStyle=WindowStyle.None;ExtendsContentIntoTitleBar=true;
        var root=new DockPanel();Content=root;
        var header=new DockPanel{Height=46,Margin=new Thickness(8,2,8,2)};DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
        System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(header,true);
        var controls=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(controls,Dock.Right);header.Children.Add(controls);
        var min=Ui.Add(controls,"최소화",()=>WindowActions.Minimize(this));min.Content="−";min.Width=36;min.Padding=new Thickness(6);
        WindowActions.AddMaximize(controls,this);
        var close=Ui.Add(controls,"닫기",Close);close.Content="×";close.Width=36;close.Padding=new Thickness(6);
        var title=new Border{Background=Brushes.Transparent,Child=new TextBlock{Text="텍스트 추출",FontWeight=FontWeights.SemiBold,FontSize=17,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(8,0,0,0)}};
        title.MouseLeftButtonDown+=(_,e)=>WindowActions.TitleMouseDown(this,e);header.Children.Add(title);
        DockPanel.SetDock(status,Dock.Bottom);root.Children.Add(status);
        actions.Margin=new Thickness(8);DockPanel.SetDock(actions,Dock.Bottom);root.Children.Add(actions);
        var copy=Ui.Add(actions,"복사",()=>_ = CopyAsync());Ui.Primary(copy);copy.ToolTip="선택한 글자가 있으면 선택 부분만, 없으면 전체 복사";
        Ui.Add(actions,"전체 선택",()=>{ResultText.Focus();ResultText.SelectAll();});
        Ui.Add(actions,"줄바꿈 정리",()=>{ResultText.Text=OcrText.JoinLines(ResultText.Text);status.Text="줄바꿈을 공백으로 바꿨습니다. Ctrl+Z로 되돌릴 수 있습니다.";});
        Ui.Add(actions,"TXT 저장",Save);
        DataObject.AddCopyingHandler(ResultText,(_,e)=>{
            e.DataObject.SetData("CanIncludeInClipboardHistory",new MemoryStream(new byte[4]));
            e.DataObject.SetData("CanUploadToCloudClipboard",new MemoryStream(new byte[4]));
        });
        ResultText.Margin=new Thickness(12,0,12,0);root.Children.Add(ResultText);
        PreviewKeyDown+=async(_,e)=>{if(e.Key==Key.Escape){Close();e.Handled=true;}else if(e.Key==Key.C&&Keyboard.Modifiers==ModifierKeys.Control){e.Handled=true;await CopyAsync();}};
        ResultText.CommandBindings.Add(new CommandBinding(ApplicationCommands.Copy,async(_,e)=>{e.Handled=true;await CopyAsync();},(_,e)=>{e.CanExecute=actions.IsEnabled;e.Handled=true;}));
        Closed+=(_,_)=>{closed=true;cancellation.Cancel();};
    }
    internal async Task RecognizeAsync(BitmapSource image){
        try{
            string result=await OcrService.RecognizeAsync(image,cancellation.Token);
            if(closed)return;
            SetResult(result);
        }catch(OperationCanceledException){}
        catch(Exception ex){if(!closed){status.Text="텍스트를 추출하지 못했습니다. 영역을 줄이거나 u캡처를 다시 설치해 보세요. 이미지 편집은 계속 사용할 수 있습니다.";System.Diagnostics.Trace.WriteLine(ex);}}
    }
    internal void SetResult(string value){
        ResultText.Text=value;ResultText.IsReadOnly=false;actions.IsEnabled=true;ResultText.Focus();
        status.Text=string.IsNullOrWhiteSpace(value)?"텍스트를 찾지 못했습니다. 글자를 더 크게 포함해 다시 선택하세요.":"한국어·영어 · 오인식을 확인하고 수정하세요. 선택 부분 또는 전체를 복사할 수 있습니다.";
    }
    internal async Task CopyAsync(){
        if(!actions.IsEnabled||closed)return;
        string value=ResultText.SelectionLength>0?ResultText.SelectedText:ResultText.Text;
        if(string.IsNullOrEmpty(value)){status.Text="복사할 텍스트가 없습니다.";return;}
        try{await BitmapTools.CopyTextAsync(value);if(!closed)status.Text=ResultText.SelectionLength>0?"선택한 텍스트를 복사했습니다.":"전체 텍스트를 복사했습니다.";}catch(Exception ex){if(!closed)status.Text="클립보드가 사용 중입니다. 다시 복사하세요.";System.Diagnostics.Trace.WriteLine(ex);}
    }
    void Save(){
        var dialog=new Microsoft.Win32.SaveFileDialog{Filter="텍스트 파일|*.txt",FileName="Text_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".txt"};
        if(dialog.ShowDialog(this)!=true)return;
        try{File.WriteAllText(dialog.FileName,ResultText.Text,new UTF8Encoding(false));status.Text="텍스트 파일을 저장했습니다.";}catch(Exception ex){status.Text="저장 위치와 권한을 확인하세요.";System.Diagnostics.Trace.WriteLine(ex);}
    }
}
