sealed class TrackTransition {
    long? gapStart;
    long skipUntil, directUntil;
    public void Command(int action,long now){
        gapStart=null;
        skipUntil=action is -1 or 1 ? now+4000 : 0;
        directUntil=action is 0 or 2 ? now+1600 : 0;
    }
    public void Playing(){gapStart=null;}
    public bool Hold(bool wasPlaying,long now){
        if(!wasPlaying||now<directUntil){gapStart=null;return false;}
        gapStart??=now;
        if(now<skipUntil||now-gapStart.Value<2000)return true;
        gapStart=null;
        return false;
    }
}
