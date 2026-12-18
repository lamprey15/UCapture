using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Forms=System.Windows.Forms;
namespace UCapture;
public sealed class MainWindow : Wpf.Ui.Controls.FluentWindow {
    readonly HistoryStore history=new();readonly Forms.NotifyIcon tray;
    readonly ContentControl documentHost=new();readonly ListBox list=new();readonly TextBlock status=new();readonly TextBlock count=new();
    readonly Button newCaptureButton;readonly Button minimizeResultButton;readonly Button closeResultButton;readonly Button maximizeResultButton;
    HotkeyManager? hotkeys;HwndSource? source;EditorSurface? editor;CaptureEntry? current;
    readonly TaskCompletionSource<bool> initialization=new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal Task Initialization=>initialization.Task;
    bool working=true,quitting,syncSelection,initialized;
    bool Working {get=>working;set{working=value;documentHost.IsEnabled=!value;list.IsEnabled=!value;}}
    SettingsWindow? settings;
    readonly LauncherWindow launcher;
    readonly UpdateService updates=new();
    readonly System.Windows.Threading.DispatcherTimer updateTimer=new(){Interval=TimeSpan.FromHours(6)};
    readonly TextBlock updateStatus=new(){VerticalAlignment=VerticalAlignment.Center,Foreground=Ui.Accent};
    readonly Button restartUpdate=new Wpf.Ui.Controls.Button{Appearance=Wpf.Ui.Controls.ControlAppearance.Primary,Content="업데이트 후 재시작",Visibility=Visibility.Collapsed,Margin=new Thickness(10,0,0,0)};
    public MainWindow(){
        Icon=Brand.WindowIcon;Title=$"u캡처 · {typeof(MainWindow).Assembly.GetName().Version?.ToString(3)}";WindowStyle=WindowStyle.None;ExtendsContentIntoTitleBar=true;Width=1440;Height=900;MinWidth=600;MinHeight=400;WindowStartupLocation=WindowStartupLocation.CenterScreen;
        FontFamily=Ui.AppFont;FontSize=14;Background=new SolidColorBrush(Color.FromRgb(242,245,250));
        var root=new DockPanel();Content=root;
        var header=new DockPanel{Background=Brushes.White,LastChildFill=false,Margin=new Thickness(0,0,0,1)};DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
        System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(header,true);
        header.MouseLeftButtonDown+=(_,e)=>{
            DependencyObject? node=e.OriginalSource as DependencyObject;
            while(node!=null&&node!=header){if(node is Control)return;node=node is Visual?VisualTreeHelper.GetParent(node):LogicalTreeHelper.GetParent(node);}
            WindowActions.TitleMouseDown(this,e);
        };
        header.Children.Add(new TextBlock{Text="u캡처",FontSize=18,FontWeight=FontWeights.Bold,Foreground=Ui.Accent,Margin=new Thickness(16,8,20,8),VerticalAlignment=VerticalAlignment.Center});
        newCaptureButton=Ui.Tool(header,"새 캡처","region",()=>{if(!working){launcher?.RestoreAndShow();}});
        var commands=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};DockPanel.SetDock(commands,Dock.Right);header.Children.Add(commands);
        Ui.Tool(commands,"업데이트","history",()=>_ = CheckUpdatesAsync(true));Ui.Tool(commands,"이미지 열기","open",OpenImage);Ui.Tool(commands,"단축키 설정","settings",ShowSettings);
        Ui.Tool(commands,"종료","exit",Quit);
        minimizeResultButton=Ui.Add(commands,"최소화",()=>WindowActions.Minimize(this));minimizeResultButton.Content="−";minimizeResultButton.Width=36;minimizeResultButton.Padding=new Thickness(6);minimizeResultButton.ToolTip="최소화";
        maximizeResultButton=WindowActions.AddMaximize(commands,this);
        closeResultButton=Ui.Add(commands,"닫기",Close);closeResultButton.Content="×";closeResultButton.Width=36;closeResultButton.Padding=new Thickness(6);closeResultButton.ToolTip="결과창만 닫기 · 단축키는 유지됩니다";
        var footerContent=new DockPanel();
        var updatePanel=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(updatePanel,Dock.Right);footerContent.Children.Add(updatePanel);updatePanel.Children.Add(updateStatus);updatePanel.Children.Add(restartUpdate);footerContent.Children.Add(status);
        restartUpdate.Click+=async(_,_)=>await ApplyUpdateAsync();
        var footer=new Border{Background=Brushes.White,Padding=new Thickness(14,8,14,8),Child=footerContent};DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
        status.Text="최근 캡처를 불러오는 중…";
        var side=new DockPanel{Width=270,Background=Brushes.White,Margin=new Thickness(1,0,0,0)};DockPanel.SetDock(side,Dock.Right);root.Children.Add(side);
        var title=new StackPanel{Margin=new Thickness(14)};DockPanel.SetDock(title,Dock.Top);side.Children.Add(title);
        title.Children.Add(new TextBlock{Text="최근 캡처",FontSize=17,FontWeight=FontWeights.Bold});count.Margin=new Thickness(0,5,0,0);title.Children.Add(count);
        var actions=new WrapPanel{Margin=new Thickness(8)};DockPanel.SetDock(actions,Dock.Bottom);side.Children.Add(actions);
        var export=Ui.Tool(actions,"체크한 이미지 저장","save",ExportChecked);Ui.Primary(export);
        Ui.Add(actions,"전체 선택/해제",()=>{bool check=history.Entries.Any(e=>!e.IsChecked);foreach(var entry in history.Entries)entry.IsChecked=check;list.Items.Refresh();});
        Ui.Tool(actions,"현재 삭제","delete",DeleteSelected);Ui.Add(actions,"모두 삭제",ClearHistory);
        list.BorderThickness=new Thickness(0);list.ItemContainerStyle=Ui.HistoryCardStyle();list.ItemsSource=history.Entries;list.Margin=new Thickness(8,0,8,0);
        VirtualizingPanel.SetIsVirtualizing(list,true);VirtualizingPanel.SetVirtualizationMode(list,VirtualizationMode.Recycling);ScrollViewer.SetCanContentScroll(list,true);
        var template=new DataTemplate(typeof(CaptureEntry));
        var card=new FrameworkElementFactory(typeof(StackPanel));card.SetValue(StackPanel.OrientationProperty,Orientation.Horizontal);card.SetValue(FrameworkElement.WidthProperty,236.0);card.SetValue(FrameworkElement.MarginProperty,new Thickness(8));
        var checkBox=new FrameworkElementFactory(typeof(CheckBox));checkBox.SetBinding(CheckBox.IsCheckedProperty,new Binding(nameof(CaptureEntry.IsChecked)){Mode=BindingMode.TwoWay,UpdateSourceTrigger=UpdateSourceTrigger.PropertyChanged});checkBox.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);checkBox.SetValue(FrameworkElement.MarginProperty,new Thickness(0,0,8,0));checkBox.SetValue(FrameworkElement.ToolTipProperty,"이 이미지를 일괄 저장에 포함");card.AppendChild(checkBox);
        var picture=new FrameworkElementFactory(typeof(System.Windows.Controls.Image));picture.SetBinding(System.Windows.Controls.Image.SourceProperty,new Binding(nameof(CaptureEntry.Thumbnail)));picture.SetValue(FrameworkElement.WidthProperty,104.0);picture.SetValue(FrameworkElement.HeightProperty,70.0);picture.SetValue(System.Windows.Controls.Image.StretchProperty,Stretch.Uniform);card.AppendChild(picture);
        var metadata=new FrameworkElementFactory(typeof(StackPanel));metadata.SetValue(FrameworkElement.MarginProperty,new Thickness(12,0,0,0));metadata.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
        var caption=new FrameworkElementFactory(typeof(TextBlock));caption.SetBinding(TextBlock.TextProperty,new Binding(nameof(CaptureEntry.DisplayTime)));caption.SetValue(TextBlock.FontSizeProperty,14.0);metadata.AppendChild(caption);
        var dimensions=new FrameworkElementFactory(typeof(TextBlock));dimensions.SetBinding(TextBlock.TextProperty,new Binding(nameof(CaptureEntry.Dimensions)));dimensions.SetValue(TextBlock.FontSizeProperty,12.0);dimensions.SetValue(TextBlock.ForegroundProperty,Ui.Muted);dimensions.SetValue(FrameworkElement.MarginProperty,new Thickness(0,5,0,0));metadata.AppendChild(dimensions);card.AppendChild(metadata);template.VisualTree=card;list.ItemTemplate=template;
        side.Children.Add(list);root.Children.Add(documentHost);
        ShowEmpty();Working=true;
        list.SelectionChanged+=async(_,_)=>{if(syncSelection||working)return;if(list.SelectedItem is CaptureEntry entry)await SelectAsync(entry);};
        history.Entries.CollectionChanged+=(_,_)=>UpdateCount();UpdateCount();
        launcher=new LauncherWindow(Capture,ShowResults,ShowSettings,m=>hotkeys?.Current.FirstOrDefault(s=>s.Mode==m)?.ToString()??"단축키 미등록",Quit);
        var menu=new Forms.ContextMenuStrip();
        menu.Items.Add("캡처 도구 열기",null,(_,_)=>Dispatcher.Invoke(()=>{launcher.RestoreAndShow();}));
        foreach(var mode in Enum.GetValues<CaptureMode>()){var m=mode;menu.Items.Add(ModeLabel(m),null,(_,_)=>Dispatcher.Invoke(()=>Capture(m)));}
        menu.Items.Add("최근 캡처 열기",null,(_,_)=>Dispatcher.Invoke(ShowResults));
        menu.Items.Add("단축키 설정",null,(_,_)=>Dispatcher.Invoke(ShowSettings));
        menu.Items.Add("업데이트 확인",null,(_,_)=>Dispatcher.Invoke(()=>_ = CheckUpdatesAsync(true)));
        menu.Items.Add("종료",null,(_,_)=>Dispatcher.Invoke(Quit));
        tray=new Forms.NotifyIcon{Text="u캡처 · 영역 / 전체 / 창",Icon=Brand.TrayIcon,Visible=true,ContextMenuStrip=menu};
        tray.DoubleClick+=(_,_)=>Dispatcher.Invoke(()=>{launcher.RestoreAndShow();});
        SourceInitialized+=(_,_)=>EnsureHotkeySource();
        Loaded+=async(_,_)=>{
            if(initialized)return;initialized=true;
            try{EnsureHotkeySource();if(hotkeys!=null){if(!hotkeys.Apply(hotkeys.Load(),false,out var error)){if(RuntimeOptions.IsSmokeTest)throw new InvalidOperationException(error);MessageBox.Show(this,error+"\n설정에서 다른 조합을 선택하세요.","단축키 등록");}RefreshHotkeyLabels();}
                await history.LoadAsync();if(history.Entries.Count>0)await DisplayAsync(history.Entries[0]);status.Text=history.Warning??"준비됨 · 영역 단축키를 누르면 즉시 드래그 화면이 열립니다.";
            }catch(Exception ex){initialization.TrySetException(ex);if(!RuntimeOptions.IsSmokeTest)MessageBox.Show(this,"초기화 실패: "+ex.Message);}
            finally{Working=false;initialization.TrySetResult(true);if(!RuntimeOptions.IsSmokeTest){Hide();launcher.RestoreAndShow();updateTimer.Tick+=async(_,_)=>await CheckUpdatesAsync(false);updateTimer.Start();_ = CheckUpdatesAsync(false);}}
        };
        Closing+=async(_,e)=>{if(quitting)return;e.Cancel=true;if(working){Hide();return;}Working=true;try{await FlushAsync();Hide();}catch(Exception ex){MessageBox.Show(this,"최근 캡처 보관 실패: "+ex.Message);}finally{Working=false;}};
        Closed+=(_,_)=>{updateTimer.Stop();hotkeys?.Dispose();source?.RemoveHook(Hook);tray.Dispose();};
    }
    void EnsureHotkeySource(){
        if(hotkeys!=null)return;
        var helper=new WindowInteropHelper(this);var handle=helper.Handle;
        if(handle==IntPtr.Zero)handle=helper.EnsureHandle();
        source=HwndSource.FromHwnd(handle)??throw new InvalidOperationException("Capture window handle is not ready");
        source.AddHook(Hook);hotkeys=new HotkeyManager(handle);
    }
    internal static string ModeLabel(CaptureMode mode)=>mode switch{CaptureMode.Region=>"영역 캡처",CaptureMode.FullScreen=>"전체 화면",_=>"창 캡처"};
    void UpdateCount()=>count.Text=$"{history.Entries.Count} / {HistoryStore.Limit}개 · 최신순";
    void RefreshHotkeyLabels(){newCaptureButton.ToolTip=hotkeys==null?"새 캡처":string.Join("\n",hotkeys.Current.Select(key=>ModeLabel(key.Mode)+": "+key));}
    IntPtr Hook(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled){if(Native.TryCaptureHotkey(msg,w,out var mode)){handled=true;if(settings==null)Capture(mode);}return IntPtr.Zero;}

    internal async void RequestActivation(){
        await Initialization;
        if(quitting||working)return;
        if(settings!=null){settings.Activate();return;}
        launcher.RestoreAndShow();
    }
    void ShowResults(){if(working)return;launcher.Hide();Show();WindowState=WindowState.Normal;Activate();}
    internal void ShowOperationError(){status.Text="작업을 완료하지 못했습니다. 다시 시도하세요. 오류 기록은 이 PC에만 보관됩니다.";}
    void ShowEmpty(){editor=null;current=null;documentHost.Content=new TextBlock{Text="캡처할 화면을 선택하세요\n\n영역 · 전체 화면 · 창\n\n최근 캡처는 오른쪽에서 다시 열 수 있습니다.",TextAlignment=TextAlignment.Center,FontSize=21,Foreground=Brushes.SlateGray,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};}
    void ShowSettings(){if(working||hotkeys==null)return;if(settings!=null){settings.Activate();return;}launcher.Hide();Show();settings=new SettingsWindow(hotkeys){Owner=this};hotkeys.Suspend();try{settings.ShowDialog();}finally{settings=null;if(!hotkeys.Resume(out var error))MessageBox.Show(this,error,"단축키 재등록");RefreshHotkeyLabels();}}
    async Task FlushAsync(){if(current!=null&&editor?.Dirty==true){await history.UpdateAsync(current,editor.Render());editor.MarkClean();list.Items.Refresh();}}
    async Task DisplayAsync(CaptureEntry entry){var image=await Task.Run(()=>BitmapTools.Load(entry.Path));editor=new EditorSurface(image,CropResult);current=entry;documentHost.Content=editor;syncSelection=true;list.SelectedItem=entry;list.ScrollIntoView(entry);syncSelection=false;status.Text=$"{entry.Label} · {image.PixelWidth} × {image.PixelHeight} px · 최근 캡처는 이 PC에 보관됩니다.";}
    async Task SelectAsync(CaptureEntry entry){if(entry==current)return;Working=true;try{await FlushAsync();await DisplayAsync(entry);}catch(Exception ex){syncSelection=true;list.SelectedItem=current;syncSelection=false;MessageBox.Show(this,"캡처 열기 실패: "+ex.Message);}finally{Working=false;}}
    async Task AddAsync(BitmapSource image){var entry=await history.AddAsync(image);await DisplayAsync(entry);if(history.Warning!=null)status.Text=history.Warning;WindowActions.Restore(this);if(WindowState==WindowState.Normal)FitResultWindow(image);Activate();}
    void FitResultWindow(BitmapSource image){
        var handle=new WindowInteropHelper(this).Handle;var screen=Forms.Screen.FromHandle(handle).WorkingArea;var dpi=VisualTreeHelper.GetDpi(this);
        var desired=Native.ResultWindowSize(image.PixelWidth,image.PixelHeight,screen.Size,dpi.DpiScaleX,dpi.DpiScaleY);
        var currentScreen=Forms.Screen.FromHandle(handle).Bounds;
        int x=Math.Clamp(currentScreen.Left+(currentScreen.Width-desired.Width)/2,screen.Left,screen.Right-desired.Width);
        int y=Math.Clamp(currentScreen.Top+(currentScreen.Height-desired.Height)/2,screen.Top,screen.Bottom-desired.Height);
        Native.SetWindowPos(handle,IntPtr.Zero,x,y,desired.Width,desired.Height,0x0014);
    }
    async void ExportChecked(){
        if(working)return;
        if(!history.Entries.Any(e=>e.IsChecked)){status.Text="오른쪽에서 저장할 이미지에 체크하세요.";return;}
        var dialog=new Microsoft.Win32.OpenFolderDialog{Title="체크한 이미지를 저장할 폴더 선택"};if(dialog.ShowDialog(this)!=true)return;
        Working=true;try{await FlushAsync();var result=await history.ExportCheckedAsync(dialog.FolderName);status.Text=$"선택 저장: {result.Saved}개 완료"+(result.Failed>0?$" · {result.Failed}개 실패 — 파일과 권한을 확인하세요.":" · PNG 원본 화질");}catch(Exception ex){status.Text="선택 저장 실패: "+ex.Message;}finally{Working=false;}
    }
    async void Capture(CaptureMode mode){
        if(working)return;Working=true;bool wasVisible=IsVisible,launcherVisible=launcher.IsVisible;var previousState=WindowState;
        try{
            await FlushAsync();Hide();launcher.Hide();await Task.Delay(90);
            var bounds=Forms.SystemInformation.VirtualScreen;var targets=mode==CaptureMode.Window?Native.Windows():new System.Collections.Generic.List<WindowTarget>();
            var screenshot=await Task.Run(()=>Native.Snapshot(bounds));BitmapSource? image=screenshot;
            if(mode!=CaptureMode.FullScreen){var overlay=new SelectionWindow(screenshot,bounds,mode,targets);image=overlay.ShowDialog()==true?overlay.Result:null;}
            if(image!=null)await AddAsync(image);else if(wasVisible){Show();WindowState=previousState;}else if(launcherVisible)launcher.Show();
        }catch(Exception ex){if(wasVisible){Show();WindowState=previousState;}else if(launcherVisible)launcher.Show();MessageBox.Show("캡처 실패: "+ex.Message,"u캡처");}
        finally{Working=false;}
    }
    async void OpenImage(){if(working)return;var dialog=new Microsoft.Win32.OpenFileDialog{Filter="이미지|*.png;*.jpg;*.jpeg;*.bmp"};if(dialog.ShowDialog(this)!=true)return;Working=true;try{await FlushAsync();var image=await Task.Run(()=>BitmapTools.Detach(BitmapTools.Load(dialog.FileName)));await AddAsync(image);}catch(Exception ex){MessageBox.Show(this,"열기 실패: "+ex.Message);}finally{Working=false;}}
    async void CropResult(BitmapSource image){if(working)return;Working=true;try{await FlushAsync();await AddAsync(image);}catch(Exception ex){MessageBox.Show(this,"자르기 실패: "+ex.Message);}finally{Working=false;}}
    async void DeleteSelected(){if(working||current==null)return;Working=true;try{var entry=current;await history.RemoveAsync(entry);ShowEmpty();if(history.Entries.Count>0)await DisplayAsync(history.Entries[0]);}catch(Exception ex){MessageBox.Show(this,"삭제 실패: "+ex.Message);}finally{Working=false;}}
    async void ClearHistory(){if(working)return;if(MessageBox.Show(this,"최근 캡처 30개와 편집한 내용을 모두 삭제할까요? 별도로 저장한 파일은 유지됩니다.","최근 캡처 삭제",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;Working=true;try{await history.ClearAsync();ShowEmpty();}catch(Exception ex){MessageBox.Show(this,"삭제 실패: "+ex.Message);}finally{Working=false;}}
    internal async Task ValidateRuntimeAsync(string output,System.Collections.Generic.IDictionary<string,string> results)
    {
        if(hotkeys?.Current.Length!=3)throw new InvalidOperationException("Three capture hotkeys were not registered.");
        results["HotkeyRegistration"]="passed";
        if(!tray.Visible)throw new InvalidOperationException("Tray icon is not active.");
        results["Tray"]="passed";
        if(!Application.Current.Resources.MergedDictionaries.Any(d=>d is Wpf.Ui.Markup.ThemesDictionary)||!Application.Current.Resources.MergedDictionaries.Any(d=>d is Wpf.Ui.Markup.ControlsDictionary))throw new InvalidOperationException("Fluent theme resources missing.");
        if(!File.Exists(Path.Combine(AppContext.BaseDirectory,"Licenses","WPF-UI.txt"))||!File.Exists(Path.Combine(AppContext.BaseDirectory,"Licenses","Fluent-System-Icons.txt")))throw new InvalidOperationException("Third party licenses missing from published application.");
        results["FluentThemeAndLicenses"]="passed";
        Native.SendMessage(new WindowInteropHelper(this).Handle,0x020A,new IntPtr(0xFF880000L),IntPtr.Zero);
        results["WheelMessageWithoutOverflow"]="passed";
        launcher.Show();
        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.ContextIdle);
        RuntimeSmoke.SaveWindow(launcher,Path.Combine(output,"launcher.png"));
        results["LauncherRendered"]="passed";
        await launcher.ValidateControlsAsync();results["LauncherDragMinimizeCloseRestore"]="passed";results["LauncherTitleDoubleClickAndMaximizeRestore"]="passed";
        launcher.Hide();
        // Relaunch the real executable while the first instance is hidden.
        Hide();
        var launch=new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath!){UseShellExecute=false};
        launch.ArgumentList.Add("--smoke-test");launch.ArgumentList.Add("--smoke-output");launch.ArgumentList.Add(output);
        using(var second=System.Diagnostics.Process.Start(launch)??throw new InvalidOperationException("Second launch failed.")){
            using var timeout=new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(15));
            try{await second.WaitForExitAsync(timeout.Token);}catch(OperationCanceledException){second.Kill();throw new InvalidOperationException("Second launch did not exit.");}
            if(second.ExitCode!=0)throw new InvalidOperationException("Second launch failed.");
        }
        for(int attempt=0;attempt<50&&!launcher.IsVisible;attempt++)await Task.Delay(100);
        if(!launcher.IsVisible)throw new InvalidOperationException("Second launch did not reveal the existing launcher.");
        results["SecondLaunchActivation"]="passed";launcher.Hide();
        var bounds=Forms.SystemInformation.VirtualScreen;
        var screenshot=Native.Snapshot(bounds);
        if(screenshot.PixelWidth!=bounds.Width||screenshot.PixelHeight!=bounds.Height)throw new InvalidOperationException("Desktop capture dimensions differ.");
        results["NativeDesktopCapture"]="passed";
        await AddAsync(screenshot);
        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.ContextIdle);
        RuntimeSmoke.SaveWindow(this,Path.Combine(output,"editor.png"));
        if(current==null||editor==null||history.Entries.Count!=1)throw new InvalidOperationException("Captured image was not opened in the editor.");
        results["EditorRendered"]="passed";
        var work=Forms.Screen.FromHandle(new WindowInteropHelper(this).Handle).WorkingArea;var dpi=VisualTreeHelper.GetDpi(this);
        if(ActualWidth*dpi.DpiScaleX>work.Width+2||ActualHeight*dpi.DpiScaleY>work.Height+2)throw new InvalidOperationException("Result window exceeds the monitor work area.");
        results["ResultWindowFitsMonitor"]="passed";
        maximizeResultButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(WindowState!=WindowState.Maximized)throw new InvalidOperationException("Result did not maximize");
        minimizeResultButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        WindowActions.Restore(this);
        if(WindowState!=WindowState.Maximized)throw new InvalidOperationException("Result lost maximized state");
        maximizeResultButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(WindowState!=WindowState.Normal)throw new InvalidOperationException("Result did not restore size");
        results["ResultMaximizeRestore"]="passed";
        minimizeResultButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        if(WindowState!=WindowState.Minimized)throw new InvalidOperationException("Result window did not minimize");
        WindowState=WindowState.Normal;Show();
        closeResultButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Task.Delay(100);
        if(IsVisible)throw new InvalidOperationException("Result window did not hide on close");
        Show();WindowState=WindowState.Normal;Activate();results["ResultMinimizeCloseRestore"]="passed";
        await BitmapTools.CopyAsync(editor.Render());
        var copied=Clipboard.GetImage();
        if(copied==null||copied.PixelWidth!=screenshot.PixelWidth)throw new InvalidOperationException("Clipboard export failed.");
        results["Clipboard"]="passed";
        await OcrRuntimeValidation.RunAsync(this,results);
        await history.ClearAsync();
        results["IsolatedHistoryCleanup"]="passed";
    }
    internal void ValidateQuitAction(System.Collections.Generic.IDictionary<string,string> results){
        var keys=hotkeys?.Current.ToArray()??Array.Empty<HotkeySpec>();
        launcher.ExitButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(!quitting)throw new InvalidOperationException("Launcher exit action did not close the application");
        foreach(var key in keys){
            int id=1200+(int)key.Mode;
            if(!Native.RegisterHotKey(IntPtr.Zero,id,key.Modifiers|0x4000,(uint)key.VirtualKey))throw new InvalidOperationException("Capture hotkey remained registered after exit");
            Native.UnregisterHotKey(IntPtr.Zero,id);
        }
        results["ExitButtonAndHotkeyRelease"]="passed";
    }
    async Task CheckUpdatesAsync(bool manual)
    {
        if(quitting)return;
        try
        {
            updateStatus.Text="패치 확인 중…";
            var result=await updates.CheckAsync(percent=>Dispatcher.InvokeAsync(()=>updateStatus.Text=$"패치 다운로드 {percent}%"));
            if(result==UpdateResult.Busy)return;
            if(result==UpdateResult.Ready)
            {
                updateStatus.Text="새 패치 준비 완료";restartUpdate.Visibility=Visibility.Visible;
                tray.BalloonTipTitle="u캡처 업데이트";tray.BalloonTipText="새 패치를 받았습니다. 업데이트 후 재시작하거나 다음 실행 때 적용할 수 있습니다.";tray.ShowBalloonTip(5000);
                if(manual){ShowResults();if(MessageBox.Show(this,"새 패치가 준비되었습니다. 편집 내용을 보관하고 지금 재시작할까요?","u캡처 업데이트",MessageBoxButton.YesNo)==MessageBoxResult.Yes)await ApplyUpdateAsync();}
            }
            else
            {
                updateStatus.Text=result==UpdateResult.UpToDate?"최신 버전":"개발용 실행";
                if(manual)MessageBox.Show(this,result==UpdateResult.UpToDate?"최신 버전입니다.":"자동 업데이트는 GitHub Releases에서 설치한 u캡처에서 사용할 수 있습니다.","u캡처 업데이트");
            }
        }
        catch(Exception ex)
        {
            updateStatus.Text="패치 확인 실패 · 기존 기능은 계속 사용 가능";
            if(manual)MessageBox.Show(this,"업데이트를 확인하지 못했습니다.\n"+ex.Message,"u캡처 업데이트");
        }
    }
    async Task ApplyUpdateAsync()
    {
        if(working||settings!=null){updateStatus.Text="현재 작업이 끝난 뒤 재시작하세요.";return;}
        if(!updates.IsReady)return;
        Working=true;
        try
        {
            await FlushAsync();
            updates.ScheduleApply();
            quitting=true;Close();Application.Current.Shutdown();
        }
        catch(Exception ex){MessageBox.Show(this,"패치 적용을 시작하지 못했습니다: "+ex.Message);}
        finally{Working=false;}
    }
    async void Quit(){if(working)return;Working=true;try{await FlushAsync();quitting=true;Close();Application.Current.Shutdown();}catch(Exception ex){MessageBox.Show("종료 전 저장 실패: "+ex.Message);}finally{Working=false;}}
}
