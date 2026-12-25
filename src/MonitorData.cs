using System.Diagnostics;

using System.Runtime.InteropServices;

using NAudio.CoreAudioApi;

record Readings(int? Gpu,bool Bridge,bool Call){
    public static string Degrees(int? v)=>v.HasValue?v+"°C":"—";
}
static partial class MonitorData {
    [DllImport("nvml.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern int nvmlInit_v2();
    [DllImport("nvml.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern int nvmlDeviceGetHandleByIndex_v2(uint i,out IntPtr d);
    [DllImport("nvml.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern int nvmlDeviceGetTemperature(IntPtr d,uint sensor,out uint temp);
    [DllImport("nvml.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern int nvmlShutdown();
    static int? Gpu(){
        try{
            if(nvmlInit_v2()!=0)return null;
            try{
                if(nvmlDeviceGetHandleByIndex_v2(0,out var d)==0&&nvmlDeviceGetTemperature(d,0,out uint t)==0&&t<130)return (int)t;
            }finally{nvmlShutdown();}
        }catch{}
        return null;
    }
    static HashSet<int> Running(string name){
        var ids=new HashSet<int>();
        foreach(var p in Process.GetProcessesByName(name)){using(p)ids.Add(p.Id);}
        return ids;
    }
    static bool Voice(){
        var ids=Running("Discord");
        if(ids.Count==0)return false;
        using var e=new MMDeviceEnumerator();
        // Inspect only the active-session flag. No microphone samples or messages.
        foreach(var device in e.EnumerateAudioEndPoints(DataFlow.Capture,DeviceState.Active)){
            using(device)try{
                var sessions=device.AudioSessionManager.Sessions;
                for(int i=0;i<sessions.Count;i++){
                    using var s=sessions[i];
                    if(ids.Contains((int)s.GetProcessID)&&(int)s.State==1)return true;
                }
            }catch{}
        }
        return false;
    }
    public static Readings Read(bool discord){
        bool bridge=false,call=false;
        try{bridge=Running("gamesense-discord-x64").Count>0;if(bridge&&discord)call=Voice();}catch{}
        return new(Gpu(),bridge,call);
    }
}
