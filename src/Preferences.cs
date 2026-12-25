using System.Text.Json;
partial class Options {
    public List<string> Icons{get;set;}=new();
    public static bool PixelIcon(string data)=>data is {Length:64} && data.All(char.IsAsciiHexDigit);
}
partial class Nova {
    record Preferences(Options Settings,int View,bool Clock,bool Browser,bool Cover,bool Large,bool Remaining);
    readonly List<byte[]> history=new();
    byte[] checkpoint;
    bool restoring;
    byte[] Snapshot()=>JsonSerializer.SerializeToUtf8Bytes(new Preferences(settings,view,clockOn,browserMusic,showCover,largeArt,remaining));
    void Remember(){
        if(restoring)return;
        var current=Snapshot();
        if(checkpoint!=null){
            if(current.AsSpan().SequenceEqual(checkpoint))return;
            history.Add(checkpoint);
            while(history.Count>20||history.Count>1&&history.Sum(x=>x.Length)>24000000)history.RemoveAt(0);
        }
        checkpoint=current;
    }
    void ApplyPreferences(Preferences state){
        state.Settings.Validate();
        restoring=true;
        try{
            if(draftSlot>=0&&(draftSlot>=state.Settings.Designs.Count||
                !JsonSerializer.SerializeToUtf8Bytes(state.Settings.Designs[draftSlot]).AsSpan()
                    .SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(settings.Designs[draftSlot]))))draftSlot=-5;
            settings=state.Settings;
            if(!testingUi)SetKey();
            if(view!=state.View)views[state.View].PerformClick();
            clockItem.Checked=state.Clock;browserItem.Checked=state.Browser;
            artItem.Checked=state.Cover;largeItem.Checked=state.Large;remainingItem.Checked=state.Remaining;
            noticeAt=-5000;forecastAt=trialEnd=demo=gpuUntil=offEnd=0;updateInfo="";
            weather="";temp=null;gameLayout=0;nextSensor=nextRead=sent=0;previous=null;
            settings.Save();
        }finally{restoring=false;}
    }
    void UndoSettings(){
        if(history.Count==0)return;
        var state=JsonSerializer.Deserialize<Preferences>(history[^1]);
        ApplyPreferences(state);history.RemoveAt(history.Count-1);checkpoint=Snapshot();
    }
    void ResetSettings(){
        var defaults=new Options{Name=settings.Name,Designs=settings.Designs,Stars=settings.Stars,Icons=settings.Icons,Boot=settings.Boot,Badge=settings.Badge};
        ApplyPreferences(new(defaults,0,true,false,false,true,false));
    }
}
