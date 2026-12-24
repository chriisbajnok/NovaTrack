using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Status = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus;

partial class Nova {
    Session target;
    bool paused, executing;
    long pauseUntil;
    readonly ToolStripMenuItem prevButton=new("⏮   Előző szám"), playButton=new("▶   Lejátszás"),
        nextButton=new("⏭   Következő szám"), stopButton=new("■   Leállítás");
    void AddControls(ContextMenuStrip menu){
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.AddRange(new ToolStripItem[]{prevButton,playButton,nextButton,stopButton,new ToolStripSeparator()});
        prevButton.Click+=async (_,_)=>await ControlPlayer(-1);
        playButton.Click+=async (_,_)=>await ControlPlayer(0);
        nextButton.Click+=async (_,_)=>await ControlPlayer(1);
        stopButton.Click+=async (_,_)=>await ControlPlayer(2);
        tray.MouseClick+=(_,e)=>{if(e.Button==MouseButtons.Left)OpenPanel();};
        RefreshButtons();
    }
    void RefreshButtons(){
        prevButton.Enabled=playButton.Enabled=nextButton.Enabled=stopButton.Enabled=false;
        if(target==null||executing)return;
        try{
            var info=target.GetPlaybackInfo();
            var c=info.Controls;
            bool playing=info.PlaybackStatus==Status.Playing;
            playButton.Text=playing?"Ⅱ   Szünet":"▶   Lejátszás";
            playButton.Enabled=c.IsPlayPauseToggleEnabled||(playing?c.IsPauseEnabled:c.IsPlayEnabled);
            prevButton.Enabled=c.IsPreviousEnabled;
            nextButton.Enabled=c.IsNextEnabled;
            stopButton.Enabled=c.IsStopEnabled;
        }catch{}
    }
    async Task ControlPlayer(int action){
        var s=target;
        if(s==null||executing||closing)return;
        executing=true;
        RefreshButtons();
        try{
            var info=s.GetPlaybackInfo();
            transition.Command(action,Now);
            var request=action switch{
                -1=>s.TrySkipPreviousAsync(),
                1=>s.TrySkipNextAsync(),
                2=>s.TryStopAsync(),
                _ when info.Controls.IsPlayPauseToggleEnabled=>s.TryTogglePlayPauseAsync(),
                _ when info.PlaybackStatus==Status.Playing=>s.TryPauseAsync(),
                _=>s.TryPlayAsync()
            };
            if(!await request.AsTask().WaitAsync(TimeSpan.FromSeconds(3)))throw new InvalidOperationException();
            demo=0;
        }catch{
            if(!closing)tray.ShowBalloonTip(2500,"NovaTrack","A lejátszó nem fogadta el a kérést.",ToolTipIcon.Info);
        }finally{executing=false;nextRead=0;if(!closing)RefreshButtons();}
    }
}


