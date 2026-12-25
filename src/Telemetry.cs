using System.Runtime.InteropServices;
using System.IO.MemoryMappedFiles;
using System.Diagnostics;
using Windows.Devices.Enumeration;
using Windows.Devices.Bluetooth;
using System.Text.Json;
record Stats(string Cpu="—",string Ram="—",string Load="—",string Vram="—",string Fps="—",bool Usb=false);
static partial class MonitorData {
    [DllImport("kernel32")]static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
    [DllImport("kernel32")]static extern bool GlobalMemoryStatusEx([In,Out] uint[] memory);
    [DllImport("nvml.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern int nvmlDeviceGetUtilizationRates(IntPtr d,[Out]uint[] rates);
    [DllImport("nvml.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern int nvmlDeviceGetMemoryInfo(IntPtr d,[Out]ulong[] info);
    static long lastIdle,lastTotal;
    static string Rate(int pid){
        if(pid==0)return "—";
        try{
            using var f=MemoryMappedFile.OpenExisting("RTSSSharedMemoryV2",MemoryMappedFileRights.Read);
            using var a=f.CreateViewAccessor(0,0,MemoryMappedFileAccess.Read);
            if(a.ReadUInt32(0)!=0x52545353||a.ReadUInt32(4)>>16!=2)return "—";
            int size=a.ReadInt32(8),offset=a.ReadInt32(12),count=a.ReadInt32(16);
            for(long i=0;i<Math.Min(count,4096);i++){
                long k=offset+i*size;
                if(a.ReadInt32(k)!=pid)continue;
                uint end=a.ReadUInt32(k+272),delta=end-a.ReadUInt32(k+268);
                if(delta>0&&unchecked((uint)Environment.TickCount-end)<5000)return Math.Round(a.ReadUInt32(k+276)*1000d/delta).ToString();
            }
        }catch{}
        return "—";
    }
    public static (Stats,string,int) Sample(Dictionary<string,int> games){
        string cpu="—",ram="—",load="—",vram="—",name="";int layout=0,pid=0;bool usb=false;
        if(GetSystemTimes(out var idle,out var k,out var u)){
            if(lastTotal>0&&k+u>lastTotal)cpu=Math.Round(100d*(1-(idle-lastIdle)/(double)(k+u-lastTotal)))+"%";
            lastIdle=idle;lastTotal=k+u;
        }
        uint[] mem=new uint[16];mem[0]=64;if(GlobalMemoryStatusEx(mem))ram=mem[1]+"%";
        try{if(nvmlInit_v2()==0)try{
            if(nvmlDeviceGetHandleByIndex_v2(0,out var d)==0){
                uint[] rates=new uint[2];ulong[] info=new ulong[3];
                if(nvmlDeviceGetUtilizationRates(d,rates)==0)load=rates[0]+"%";
                if(nvmlDeviceGetMemoryInfo(d,info)==0)vram=(info[2]/1073741824d).ToString("0.0")+" GB";
            }
        }finally{nvmlShutdown();}}catch{}
        try{
            using var mm=new NAudio.CoreAudioApi.MMDeviceEnumerator();
            foreach(var dev in mm.EnumerateAudioEndPoints(NAudio.CoreAudioApi.DataFlow.Render,NAudio.CoreAudioApi.DeviceState.Active)){
                using(dev)if(dev.FriendlyName.Contains("Arctis Nova Pro",StringComparison.OrdinalIgnoreCase))usb=true;
            }
        }catch{}
        foreach(var p in Process.GetProcesses())using(p)try{
            if(pid==0&&games.TryGetValue(p.ProcessName,out var l)){name=p.ProcessName;pid=p.Id;layout=l;}
        }catch{}
        return(new(cpu,ram,load,vram,Rate(pid),usb),name,layout);
    }
}
partial class Nova {
    Stats stats=new();
    readonly List<DeviceWatcher> watches=new();
    readonly System.Collections.Concurrent.ConcurrentQueue<(string,bool)> events=new();
    static string DeviceName(string name,IReadOnlyDictionary<string,object> props){
        foreach(var key in new[]{"System.ItemNameDisplay","System.Devices.FriendlyName","System.Devices.Aep.ModelName"})
            if(string.IsNullOrWhiteSpace(name)&&props.TryGetValue(key,out var v)&&v is string value)name=value;
        return Clean(name);
    }
    readonly System.Collections.Concurrent.ConcurrentDictionary<string,string> connectedBt=new();
    string ConnectedNames()=>string.Join(" · ",connectedBt.Values.Where(n=>n.Length>0).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n=>n));
    void Watch(){
        const string key="System.Devices.Aep.IsConnected";
        foreach(var query in new[]{BluetoothDevice.GetDeviceSelectorFromPairingState(true),BluetoothLEDevice.GetDeviceSelectorFromPairingState(true)})try{
            var devices=new Dictionary<string,(string name,bool connected)>();
            void Update(string id,string name,bool connected){
                devices[id]=(name,connected);
                if(connected)connectedBt[id]=name;else connectedBt.TryRemove(id,out _);
            }
            var w=DeviceInformation.CreateWatcher(query,new[]{key,"System.ItemNameDisplay","System.Devices.FriendlyName","System.Devices.Aep.ModelName"},DeviceInformationKind.AssociationEndpoint);
            bool ready=false;
            w.EnumerationCompleted+=(_,_)=>{lock(devices)ready=true;};
            w.Added+=(_,d)=>{lock(devices){
                bool connected=d.Properties.TryGetValue(key,out var v)&&v is true;
                string name=DeviceName(d.Name,d.Properties);
                Update(d.Id,name,connected);if(ready&&connected)events.Enqueue((name,true));
            }};
            w.Updated+=(_,d)=>{lock(devices){
                if(!devices.TryGetValue(d.Id,out var old))return;
                string name=DeviceName("",d.Properties);if(name=="")name=old.name;
                bool b=d.Properties.TryGetValue(key,out var v)&&v is bool next?next:old.connected;
                Update(d.Id,name,b);if(ready&&b!=old.connected)events.Enqueue((name,b));
            }};
            w.Removed+=(_,d)=>{lock(devices){
                connectedBt.TryRemove(d.Id,out var removedName);
                if(devices.Remove(d.Id,out var old)&&ready&&old.connected)events.Enqueue((old.name,false));
            }};
            w.Start();watches.Add(w);
        }catch{}
    }
    string btStatus="",updateInfo="";
    void Pulse(){
        while(events.TryDequeue(out var e)){
            string name=string.IsNullOrWhiteSpace(e.Item1)?T("Ismeretlen eszköz","Unknown device"):e.Item1;
            btStatus=(e.Item2?T("Csatlakozott","Connected"):T("Leválasztva","Disconnected"))+" · "+name;
            Notify(e.Item2?Alert.Connected:Alert.Disconnected,(e.Item2?"BT + ":"BT − ")+name);
        }
        if(sleepEnd>0&&Now>=sleepEnd){sleepEnd=0;PausePlayer();}
        if(!fetching&&settings.City!=""&&Now>=forecastAt)Forecast();
    }
    async void PausePlayer(){
        try{
            var player=target;
            if(player==null||paused)return;
            transition.Command(0,Now);
            if(!await player.TryPauseAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(3)))throw new InvalidOperationException();
            nextRead=0;
        }catch{if(!closing)tray.ShowBalloonTip(2200,"NovaTrack",T("Az időzítő lejárt, de a lejátszó nem reagált.","The sleep timer expired but the player did not respond."),ToolTipIcon.Warning);}
    }
    long forecastAt;
    bool fetching;
    async void Forecast(){
        fetching=true;var city=settings.City;
        try{
            using var doc=JsonDocument.Parse(await http.GetStringAsync("https://geocoding-api.open-meteo.com/v1/search?count=1&name="+Uri.EscapeDataString(city)));
            var first=doc.RootElement.GetProperty("results")[0];
            using var data=JsonDocument.Parse(await http.GetStringAsync("https://api.open-meteo.com/v1/forecast?latitude="+first.GetProperty("latitude").GetRawText()+"&longitude="+first.GetProperty("longitude").GetRawText()+"&current=temperature_2m,weather_code"));
            if(city!=settings.City)return;
            var cur=data.RootElement.GetProperty("current");temp=(int)Math.Round(cur.GetProperty("temperature_2m").GetDouble());
            weather=cur.GetProperty("weather_code").GetInt32() switch{0=>T("Derült","Clear"),<=3=>T("Felhős","Clouds"),<=48=>T("Köd","Fog"),>=95=>T("Zivatar","Storm"),71 or 73 or 75 or 77 or 85 or 86=>T("Hó","Snow"),_=>T("Eső","Rain")};
        }catch{if(city==settings.City){temp=null;weather=T("Nincs adat","Unavailable");}}
        finally{forecastAt=city==settings.City?Now+(temp.HasValue?1800000:120000):0;fetching=false;}
    }
    async void Updates(){
        try{
            using var req=new HttpRequestMessage(HttpMethod.Get,"https://api.github.com/repos/chriisbajnok/NovaTrack/releases/latest");
            req.Headers.UserAgent.ParseAdd("NovaTrack/2.1");
            using var res=await http.SendAsync(req);
            if(!res.IsSuccessStatusCode){updateInfo=res.StatusCode==System.Net.HttpStatusCode.NotFound?T("Nincs kiadás","No release"):T("Nem elérhető","Unavailable");return;}
            using var doc=JsonDocument.Parse(await res.Content.ReadAsStringAsync());
            string tag=doc.RootElement.GetProperty("tag_name").GetString();
            updateInfo=Version.TryParse(tag.TrimStart('v','V'),out var v)&&v>typeof(Nova).Assembly.GetName().Version?T("Frissítés","Update")+" "+tag:T("Legutóbbi kiadás","Latest release")+" "+tag;
        }catch{updateInfo=T("Nem elérhető","Unavailable");}
    }
}
