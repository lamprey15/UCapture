using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Input;
namespace UCapture;
internal enum CaptureMode {Region,FullScreen,Window}
internal sealed record HotkeySpec(CaptureMode Mode,uint Modifiers,int VirtualKey){
    public override string ToString(){string mods=((Modifiers&2)!=0?"Ctrl + ":"")+((Modifiers&4)!=0?"Shift + ":"")+((Modifiers&1)!=0?"Alt + ":"")+((Modifiers&8)!=0?"Win + ":"");return mods+(VirtualKey==0x2C?"Print Screen":VirtualKey>=0x30&&VirtualKey<=0x39?((char)VirtualKey).ToString():KeyInterop.KeyFromVirtualKey(VirtualKey).ToString());}
    internal static HotkeySpec[] Defaults()=>new[]{new HotkeySpec(CaptureMode.Region,7,0x32),new HotkeySpec(CaptureMode.FullScreen,7,0x33),new HotkeySpec(CaptureMode.Window,7,0x34)};
}
internal sealed class HotkeyManager : IDisposable {
    readonly IntPtr handle;
    internal HotkeySpec[] Current {get;private set;}=Array.Empty<HotkeySpec>();
    readonly string path=System.IO.Path.Combine(HistoryStore.DataRoot,"hotkeys.json");
    internal HotkeyManager(IntPtr handle){this.handle=handle;}
    internal HotkeySpec[] Load(){try{var result=JsonSerializer.Deserialize<HotkeySpec[]>(File.ReadAllText(path));return NormalizeStored(result);}catch{return HotkeySpec.Defaults();}}
    internal static HotkeySpec[] NormalizeStored(HotkeySpec[]? specs){
        // Migrate only the complete old default set; keep valid custom choices.
        if(specs!=null&&specs.Length==3&&specs.All(s=>s!=null&&Enum.IsDefined(s.Mode)&&s.Modifiers==6&&s.VirtualKey==0x32+(int)s.Mode)&&specs.Select(s=>s.Mode).Distinct().Count()==3)return HotkeySpec.Defaults();
        return specs!=null&&Validate(specs)==null?specs:HotkeySpec.Defaults();
    }
    internal static bool ConflictsWithWindows(HotkeySpec s)=>
        (s.Modifiers==6&&s.VirtualKey>=0x31&&s.VirtualKey<=0x39)||
        (s.Modifiers==8&&(s.VirtualKey==0x4C||s.VirtualKey==0x44))||
        (s.Modifiers==1&&s.VirtualKey==0x73)||(s.Modifiers==3&&s.VirtualKey==0x2E);
    internal static string? Validate(HotkeySpec[] specs){
        if(specs==null||specs.Any(x=>x is null))return "단축키 설정이 손상되었습니다.";
        if(specs.Length!=3||specs.Select(x=>x.Mode).Distinct().Count()!=3)return "세 가지 캡처 방식의 단축키를 모두 지정하세요.";
        if(specs.Any(x=>x.VirtualKey<1||x.VirtualKey>254||(x.Modifiers&~15u)!=0||!Enum.IsDefined(x.Mode)))return "올바르지 않은 단축키입니다.";
        if(specs.Any(ConflictsWithWindows))return "Windows 기본 동작과 겹치는 단축키입니다. Ctrl+Alt+Shift 조합을 사용하세요.";
        if(specs.GroupBy(x=>(x.Modifiers,x.VirtualKey)).Any(g=>g.Count()>1))return "캡처 방식끼리 같은 단축키를 사용할 수 없습니다.";
        if(specs.Any(x=>x.Modifiers==0&&x.VirtualKey!=0x2C&&(x.VirtualKey<0x70||x.VirtualKey>0x87)))return "문자·숫자 키는 Ctrl, Shift, Alt 중 하나와 함께 지정하세요.";
        if(specs.Any(x=>x.VirtualKey is 0x10 or 0x11 or 0x12 or 0x5B or 0x5C))return "보조키만으로는 지정할 수 없습니다.";
        return null;
    }
    internal bool Apply(HotkeySpec[] specs,bool save,out string error){
        error=Validate(specs)??"";if(error!="")return false;
        var old=Current;Unregister();
        if(!Register(specs,out error)){Unregister();if(Register(old,out var restoreError))Current=old;else{Unregister();Current=Array.Empty<HotkeySpec>();error+=" 이전 단축키 복구 실패: "+restoreError;}return false;}
        if(save)try{Directory.CreateDirectory(HistoryStore.DataRoot);string temp=path+".tmp";File.WriteAllText(temp,JsonSerializer.Serialize(specs,new JsonSerializerOptions{WriteIndented=true}));File.Move(temp,path,true);}
        catch(Exception ex){Unregister();bool restored=Register(old,out var restoreError);Current=restored?old:Array.Empty<HotkeySpec>();if(!restored)Unregister();error="단축키 저장 실패: "+ex.Message+(restored?"":" / 이전 단축키 복구 실패: "+restoreError);return false;}
        Current=specs.ToArray();return true;
    }
    bool Register(HotkeySpec[] specs,out string error){foreach(var s in specs){if(!Native.RegisterHotKey(handle,100+(int)s.Mode,s.Modifiers|0x4000,(uint)s.VirtualKey)){error=$"{s.Mode}: {s} 단축키를 등록할 수 없습니다. 다른 앱·Windows의 예약 키인지 확인하세요.";return false;}}error="";return true;}
    void Unregister(){for(int i=0;i<3;i++)Native.UnregisterHotKey(handle,100+i);}
    internal void Suspend()=>Unregister();
    internal bool Resume(out string error){Unregister();if(Register(Current,out error))return true;Unregister();Current=Array.Empty<HotkeySpec>();return false;}
    public void Dispose()=>Unregister();
}
