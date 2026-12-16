using System;
using System.Globalization;
using System.Buffers.Binary;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
namespace UCapture;
internal sealed class CaptureEntry {
    public bool IsChecked {get;set;}
    public string Id {get;init;}="";
    public string Label {get;init;}="";
    public string Path {get;init;}="";
    public string Dimensions {get;init;}="";
    public string DisplayTime=>DateTime.TryParseExact(Label,"yyyy-MM-dd HH-mm-ss-fff",CultureInfo.InvariantCulture,DateTimeStyles.None,out var time)?(time.Date==DateTime.Today?"오늘 "+time.ToString("HH:mm"):time.ToString("MM/dd HH:mm")):Label;
    public BitmapSource Thumbnail {get;set;}=null!;
}
internal sealed class HistoryStore {
    internal const int Limit=30;
    internal static string DataRoot=>RuntimeOptions.IsSmokeTest?RuntimeOptions.TestDataRoot:System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"UCapture");
    readonly string directory;
    internal ObservableCollection<CaptureEntry> Entries {get;}=new();
    internal string? Warning {get;private set;}
    internal HistoryStore(string? directory=null){this.directory=directory??System.IO.Path.Combine(DataRoot,"History");Directory.CreateDirectory(this.directory);}
    internal async Task LoadAsync(){
        var loaded=await Task.Run(()=>{
            var entries=new System.Collections.Generic.List<CaptureEntry>();
            foreach(var path in Directory.GetFiles(directory,"*.png").OrderByDescending(System.IO.Path.GetFileName)){
                try{if(entries.Count>=Limit){File.Delete(path);continue;}entries.Add(Entry(path,BitmapTools.Load(path,200)));}
                catch(Exception ex){Warning="일부 최근 캡처를 읽거나 정리하지 못했습니다: "+ex.Message;}
            }return entries;
        });foreach(var entry in loaded)Entries.Add(entry);
    }
    CaptureEntry Entry(string path,BitmapSource thumbnail){
        Span<byte> header=stackalloc byte[24];using(var stream=File.OpenRead(path))stream.ReadExactly(header);
        string dimensions=$"{BinaryPrimitives.ReadInt32BigEndian(header.Slice(16,4))} × {BinaryPrimitives.ReadInt32BigEndian(header.Slice(20,4))}";
        return new(){Id=System.IO.Path.GetFileNameWithoutExtension(path),Label=System.IO.Path.GetFileNameWithoutExtension(path).Split('_')[0],Path=path,Thumbnail=thumbnail,Dimensions=dimensions};
    }
    internal async Task<CaptureEntry> AddAsync(BitmapSource image){
        string path=System.IO.Path.Combine(directory,DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss-fff")+"_"+Guid.NewGuid().ToString("N")+".png");
        var entry=await Task.Run(()=>{BitmapTools.AtomicPng(image,path);return Entry(path,BitmapTools.Thumbnail(image));});
        Entries.Insert(0,entry);
        while(Entries.Count>Limit){var last=Entries[^1];try{await Task.Run(()=>File.Delete(last.Path));Entries.RemoveAt(Entries.Count-1);}catch(Exception ex){Warning="오래된 캡처 파일 삭제 실패: "+ex.Message;throw;}}
        return entry;
    }
    internal async Task UpdateAsync(CaptureEntry entry,BitmapSource image){
        await Task.Run(()=>BitmapTools.AtomicPng(image,entry.Path));
        var thumb=BitmapTools.Thumbnail(image);entry.Thumbnail=thumb;
    }
    internal async Task RemoveAsync(CaptureEntry entry){await Task.Run(()=>File.Delete(entry.Path));Entries.Remove(entry);}
    internal async Task<(int Saved,int Failed)> ExportCheckedAsync(string folder){
        var selected=Entries.Where(e=>e.IsChecked).ToArray();Directory.CreateDirectory(folder);
        return await Task.Run(()=>{
            int saved=0,failed=0;
            foreach(var entry in selected){
                string? created=null;
                try{
                    using var source=File.OpenRead(entry.Path);
                    string stem=Path.GetFileNameWithoutExtension(entry.Path);int suffix=0;
                    while(true){
                        string target=Path.Combine(folder,stem+(suffix==0?"":"_"+suffix)+".png");
                        FileStream destination;
                        try{destination=new FileStream(target,FileMode.CreateNew,FileAccess.Write,FileShare.None);}catch(IOException)when(File.Exists(target)){suffix++;continue;}
                        created=target;using(destination)source.CopyTo(destination);saved++;break;
                    }
                }catch{failed++;if(created!=null)try{File.Delete(created);}catch{}}
            }
            return(saved,failed);
        });
    }
    internal async Task ClearAsync(){
        // Include unreadable images and interrupted writes, not just loaded entries.
        var failures=new System.Collections.Generic.List<Exception>();
        foreach(var path in Directory.EnumerateFiles(directory).Where(p=>p.EndsWith(".png",StringComparison.OrdinalIgnoreCase)||p.EndsWith(".png.tmp",StringComparison.OrdinalIgnoreCase)).ToArray()){
            try{await Task.Run(()=>File.Delete(path));var entry=Entries.FirstOrDefault(e=>e.Path==path);if(entry!=null)Entries.Remove(entry);}catch(Exception ex){failures.Add(ex);}
        }
        if(failures.Count>0)throw new AggregateException("일부 캡처를 삭제하지 못했습니다. 파일 사용 여부와 권한을 확인하세요.",failures);
        Entries.Clear();Warning=null;
    }
}
