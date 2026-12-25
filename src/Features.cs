partial class Nova {
    ToolStripMenuItem browserItem;
    string source="Player";
    static readonly Song idleScreen=new("","");
    static string PrefPath(string file){
        string prefix=Environment.GetCommandLineArgs().FirstOrDefault(a=>a is "--regression" or "--studio-test");
        return Path.Combine(AppContext.BaseDirectory,prefix==null?file:prefix[2..]+"-"+file);
    }
    static string Pref(string name)=>PrefPath(name+".off");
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
            clockItem=b;
        }
        Option("Idle clock","clock",clockOn,x=>clockOn=x);
        var browser=browserItem=new ToolStripMenuItem("Use YouTube Music icon for browsers"){Checked=browserMusic,CheckOnClick=true};
        browser.CheckedChanged+=(_,_)=>{
            browserMusic=browser.Checked;
            try{if(browserMusic)File.WriteAllText(Pref("browser-auto"),"0");else File.Delete(Pref("browser-auto"));}catch{}
        };
    }
    Display BuildDisplay(Song track){
        string icon=browserMusic&&source=="Browser"?"YouTube Music":source;
        return new Display(icon,track==idleScreen);
    }
}
