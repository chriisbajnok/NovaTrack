partial class Nova {
    readonly ToolStripMenuItem sourceLabel=new("Source"){Enabled=false};
    string source="Player";
    static readonly Song idleScreen=new("","");
    static string Pref(string name)=>Path.Combine(AppContext.BaseDirectory,name+".off");
    bool clockOn=!File.Exists(Pref("clock")), browserMusic=File.Exists(Pref("browser-auto"));
    static string Detect(string app,string album,string subtitle){
        var id=app.ToLowerInvariant();
        if(id.Contains("spotify"))return "Spotify";
        if(id.Contains("youtube")||id.Contains("music.youtube.com")||
            string.Equals(album,"YouTube Music",StringComparison.OrdinalIgnoreCase)||
            string.Equals(subtitle,"YouTube Music",StringComparison.OrdinalIgnoreCase))return "YouTube Music";
        return new[]{"chrome","firefox","edge","brave","opera","vivaldi","browser","chromium","arc.exe"}.Any(id.Contains)?"Browser":"Player";
    }
    void AddOptions(ContextMenuStrip menu){
        void Option(string label,string name,bool value,Action<bool> apply){
            var b=new ToolStripMenuItem(label){Checked=value,CheckOnClick=true};
            b.CheckedChanged+=(_,_)=>{
                apply(b.Checked);sent=0;
                try{if(b.Checked)File.Delete(Pref(name));else File.WriteAllText(Pref(name),"0");}catch{}
            };
            menu.Items.Add(b);
        }
        menu.Items.Add(sourceLabel);
        Option("Show clock when idle","clock",clockOn,x=>clockOn=x);
        var browser=new ToolStripMenuItem("Use YouTube Music icon for browsers"){Checked=browserMusic,CheckOnClick=true};
        browser.CheckedChanged+=(_,_)=>{
            browserMusic=browser.Checked;
            try{if(browserMusic)File.WriteAllText(Pref("browser-auto"),"0");else File.Delete(Pref("browser-auto"));}catch{}
        };
        menu.Items.Add(browser);
        menu.Items.Add(new ToolStripSeparator());
    }
    Display BuildDisplay(Song track){
        string icon=browserMusic&&source=="Browser"?"YouTube Music":source;
        return new Display(icon,track==idleScreen);
    }
}
