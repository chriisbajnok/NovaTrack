partial class Nova {
    static void Regression(){
        var n=new Nova();n.timer.Stop();n.tray.Visible=false;n.testingUi=true;
        n.settings=new Options();n.skipIntro=true;
        List<string> report=new();
        void Check(string name,bool ok)=>report.Add((ok?"PASS ":"FAIL ")+name);
        n.settings.Night=true;n.settings.From=n.settings.To=7;
        Check("identical night start and end",!n.NightTime);
        n.settings.Night=false;
        n.Notify(Alert.Preview,"test");n.noticeAt=Now-3000;
        Check("alert preview length",n.trialEnd-Now<=3000);
        n.Test("idle");n.views[1].PerformClick();
        Check("switch to classic during preview",!n.Testing);
        n.views[0].PerformClick();
        n.Test("");n.Replay();n.ShowGpu();Check("GPU cancels intro",!n.forceIntro);
        n.Test("game");n.Rest(true);n.Rest(false);Check("rest cancels trial",!n.Testing);
        n.Test("");n.settings.Games=new(){{"App",0},{"app",1}};
        bool rejected=false;try{n.settings.Validate();}catch{rejected=true;}
        Check("duplicate process names",rejected);
        n.settings=new Options();n.settings.Scene=9;
        rejected=false;try{n.settings.Validate();}catch{rejected=true;}
        Check("missing GIF not selectable",rejected);
        n.settings=new Options();n.settings.Player=1;
        n.settings.Designs.Add(Preset(2));
        n.Message("{\"cmd\":\"delete\",\"val\":0}");
        Check("delete inactive design preserves active player",n.settings.Player==1);
        n.settings=new Options{Player=5,Designs=[Preset(1),Preset(2)]};
        n.Message("{\"cmd\":\"delete\",\"val\":0}");
        Check("delete preceding design remaps active player",n.settings.Player==4);
        n.settings=new Options();n.settings.Idle=4;n.settings.Rotate=true;n.Test("idle");
        Check("idle preview matches selection",n.IdleId==4);
        n.settings.Island=false;n.noticeAt=-5000;n.Notify(Alert.Connected,"device");
        Check("master mute",!n.Showing);
        n.settings=new Options{Accent=2};n.settings.Save();
        n.settings.Accent=4;n.settings.Save();
        Check("round trip settings",!n.settings.SaveFailed&&Options.Load().Accent==4);
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"regression.json"),"{");
        Check("read backup after damaged JSON",Options.Load().Accent==2);
        n.settings.Save();
        Check("recover by saving again",Options.Load().Accent==4);
        n.settings.Action="missing";n.settings.Save();
        Check("invalid save leaves previous settings intact",n.settings.SaveFailed&&Options.Load().Action=="gpu");
        n.settings=new Options();n.settings.Quiet=true;n.Test("game");
        Check("gaming suppresses real alerts",!n.Allowed(Alert.Connected));
        n.Test("");n.muteEnd=0;
        n.settings.Games=new(){{"test",4}};n.settings.Designs=[Preset(1),Preset(2)];
        n.Message("{\"cmd\":\"delete\",\"val\":0}");
        Check("game layout remapped",n.settings.Games["test"]==3);
        n.settings=new Options{Player=1};n.song=new Song("Example","Artist");
        n.duration=0;n.speed=0;
        Check("live stream player",n.Design(40,Preset(1)).Any(v=>v!=0));
        Check("long title safe at day boundaries",Scroll(new string('x',100),16,3000000000L).Length==16);
        n.tray.Dispose();File.WriteAllLines("regression.txt",report);
        if(report.Any(line=>line.StartsWith("FAIL")))Environment.ExitCode=1;
    }
}
