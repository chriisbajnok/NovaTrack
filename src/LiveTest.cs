partial class Nova {
    static void LiveTest(){
        var t=new TrackTransition();
        if(t.Hold(false,0))throw new Exception("Startup");
        if(!t.Hold(true,100)||!t.Hold(true,1900))throw new Exception("Gap");
        t.Playing();
        if(!t.Hold(true,2400)||t.Hold(true,4400))throw new Exception("Pause");
        foreach(int action in new[]{1,-1}){
            t.Command(action,5000);
            if(!t.Hold(true,5100)||!t.Hold(true,8500)||t.Hold(true,9100))throw new Exception("Skip");
            t.Playing();
        }
        t.Command(0,10000);
        if(t.Hold(true,10100))throw new Exception("Direct pause");
        foreach(int h in Oled.Heights){
            foreach(var kind in new[]{"idle","pause","slide","music"}){
                var data=new Display("Böngésző",kind=="idle");
                var bits=Oled.Render(h,"Éjféli járat","NovaTrack","1:23","3:45",.37,kind=="slide"?125:750,true,kind=="pause",display:data);
                if(bits.Length!=16*h||bits.All(x=>x==0))throw new Exception(kind);
                File.Move($"preview-{h}.png",$"{kind}-{h}.png",true);
            }
        }
        foreach(int h in Oled.Heights){
            for(int ms=0;ms<Oled.IntroMs;ms+=48){
                var frame=Oled.Special(h,ms,"NovaTrack",null);
                if(frame.Length!=16*h||(ms<7500&&frame.All(b=>b==0)))throw new Exception("Intro");
            }
        }
        File.WriteAllText("live-test.txt","Transitions, pause, skip, idle and 16 frames and 636 intro frames OK");
    }
}
