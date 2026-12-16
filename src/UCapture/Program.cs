using System;
using System.IO;
using System.Threading;
using System.Windows;
using Velopack;
namespace UCapture;
public static class Program
{
    [STAThread] public static int Main(string[] args)
    {
        VelopackApp.Build().Run();
        RuntimeOptions.IsSmokeTest=Array.IndexOf(args,"--smoke-test")>=0;
        string mutexName=RuntimeOptions.IsSmokeTest?"Local\\UCapture.Validation."+Environment.ProcessId:"Local\\UCapture.Instance";
        using var mutex=new Mutex(true,mutexName,out bool first);
        if(!first){MessageBox.Show("u캡처가 실행 중입니다. 트레이 아이콘을 확인하세요.");return 0;}
        var app=new Application {ShutdownMode=ShutdownMode.OnExplicitShutdown};
        app.Resources.Add(typeof(System.Windows.Controls.Button),Ui.ButtonStyle());
        app.Exit+=(_,_)=>Brand.TrayIcon.Dispose();
        if(RuntimeOptions.IsSmokeTest)
        {
            int index=Array.IndexOf(args,"--smoke-output");
            string output=index>=0&&index+1<args.Length?args[index+1]:Path.Combine(Environment.CurrentDirectory,"validation","runtime");
            return RuntimeSmoke.Run(app,output);
        }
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
