using System;
using System.IO;
using System.Threading;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using Velopack;
namespace UCapture;
public static class Program
{
    [STAThread] public static int Main(string[] args)
    {
        VelopackApp.Build().Run();
        RuntimeOptions.IsSmokeTest=Array.IndexOf(args,"--smoke-test")>=0;
        int outputIndex=Array.IndexOf(args,"--smoke-output");
        string output=outputIndex>=0&&outputIndex+1<args.Length?Path.GetFullPath(args[outputIndex+1]):Path.Combine(Environment.CurrentDirectory,"validation","runtime");
        string instance=RuntimeOptions.IsSmokeTest?"UCapture.Validation."+Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(output))):"UCapture.Instance";
        using var signal=new EventWaitHandle(false,EventResetMode.AutoReset,"Local\\"+instance+".Activate");
        using var mutex=new Mutex(true,"Local\\"+instance,out bool first);
        if(!first){
            // The launched process may transfer its foreground permission to the owner.
            foreach(var process in Process.GetProcessesByName(Process.GetCurrentProcess().ProcessName))using(process){
                try{if(process.Id!=Environment.ProcessId&&process.SessionId==Process.GetCurrentProcess().SessionId&&string.Equals(process.MainModule?.FileName,Environment.ProcessPath,StringComparison.OrdinalIgnoreCase))Native.AllowSetForegroundWindow((uint)process.Id);}catch{}
            }
            signal.Set();return 0;
        }
        var app=new Application {ShutdownMode=ShutdownMode.OnExplicitShutdown};
        app.Resources.Add(typeof(System.Windows.Controls.Button),Ui.ButtonStyle());
        app.Exit+=(_,_)=>Brand.TrayIcon.Dispose();
        var activation=ThreadPool.RegisterWaitForSingleObject(signal,(_,_)=>{
            if(!app.Dispatcher.HasShutdownStarted)app.Dispatcher.BeginInvoke(new Action(()=>{
                foreach(Window window in app.Windows)if(window is MainWindow existing){existing.RequestActivation();break;}
            }));
        },null,Timeout.Infinite,false);
        app.Exit+=(_,_)=>activation.Unregister(null);
        if(RuntimeOptions.IsSmokeTest)return RuntimeSmoke.Run(app,output);
        var main=new MainWindow();
        app.DispatcherUnhandledException+=(_,e)=>{
            // Keep recoverable UI failures inline; diagnostic text stays on this PC.
            try{Directory.CreateDirectory(HistoryStore.DataRoot);File.WriteAllText(Path.Combine(HistoryStore.DataRoot,"last-error.log"),DateTimeOffset.Now+"\n"+e.Exception);}catch{}
            main.ShowOperationError();e.Handled=true;
        };
        app.Run(main);
        return 0;
    }
}
