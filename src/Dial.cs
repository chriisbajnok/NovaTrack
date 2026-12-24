using HidSharp;
sealed class Dial : IDisposable{
    readonly CancellationTokenSource stop=new();
    public volatile bool Enabled;
    int hits;
    public bool Take()=>Interlocked.Exchange(ref hits,0)>0;
    public Dial(){Task.Run(Listen);}
    async Task Listen(){
        while(!stop.IsCancellationRequested){
            try{
                if(Enabled){
                    var devices=DeviceList.Local.GetHidDevices(0x1038,0x12e0)
                        .Where(x=>x.DevicePath.Contains("mi_04",StringComparison.OrdinalIgnoreCase));
                    await Task.WhenAll(devices.Select(d=>Task.Run(()=>Read(d))).ToArray());
                }
            }catch{}
            await Task.Delay(1500);
        }
    }
    internal sealed class Gesture{
        int last=-1,previous=-1,changes;
        long at;
        public bool Feed(int value,long now){
            if(value==last)return false;
            if(now-at>1700||Math.Abs(last-value)!=1)changes=0;
            else changes=previous==value?changes+1:1;
            previous=last;last=value;at=now;
            if(changes<3)return false;
            changes=0;last=previous=-1;return true;
        }
    }
    void Read(HidDevice d){
        using var s=d.Open();s.ReadTimeout=500;
        var b=new byte[d.GetMaxInputReportLength()];var gesture=new Gesture();
        while(Enabled&&!stop.IsCancellationRequested){
            try{
                int n=s.Read(b);
                if(n>=3&&b[0]==7&&b[1]==0x25&&b[2]<=56&&gesture.Feed(b[2],Environment.TickCount64))
                    Interlocked.Exchange(ref hits,1);
            }catch(TimeoutException){}
        }
    }
    public void Dispose()=>stop.Cancel();
}
