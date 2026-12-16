using System;
using System.Threading.Tasks;
using Velopack;
using Velopack.Sources;
namespace UCapture;
internal enum UpdateResult { NotInstalled, UpToDate, Ready, Busy }
internal sealed class UpdateService
{
    internal const string RepositoryUrl="https://github.com/lamprey15/UCapture";
    readonly UpdateManager manager=new(new GithubSource(RepositoryUrl,accessToken:null,prerelease:false));
    bool checking;
    UpdateInfo? downloaded;
    internal bool IsReady=>downloaded!=null||manager.UpdatePendingRestart!=null;
    internal async Task<UpdateResult> CheckAsync(Action<int> progress)
    {
        if(checking)return UpdateResult.Busy;
        if(!manager.IsInstalled)return UpdateResult.NotInstalled;
        if(IsReady)return UpdateResult.Ready;
        checking=true;
        try
        {
            var update=await manager.CheckForUpdatesAsync();
            if(update==null)return UpdateResult.UpToDate;
            await manager.DownloadUpdatesAsync(update,progress);
            downloaded=update;
            return UpdateResult.Ready;
        }
        finally{checking=false;}
    }
    // Start the updater first, then let the application flush/close gracefully.
    // Program.Main handles lifecycle hooks before acquiring our single-instance mutex.
    internal void ScheduleApply()
    {
        if(downloaded!=null)manager.WaitExitThenApplyUpdates(downloaded.TargetFullRelease,restart:true);
        else if(manager.UpdatePendingRestart is { } pending)manager.WaitExitThenApplyUpdates(pending,restart:true);
        else throw new InvalidOperationException("적용할 업데이트가 없습니다.");
    }
}
