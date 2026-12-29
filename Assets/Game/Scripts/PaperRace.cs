using UnityEngine;

// A race belongs to the puddle. Opening the map pauses it. Walking away
// leaves the boats available to pick again without changing either quest.
public sealed class PaperRace
{
    static readonly float[] Berths={410,730,1050};
    public const float Start=430, Finish=1295, LaunchTime=.8f;
    public int PlayerBoat {get;private set;}=-1;
    public int Rival => (PlayerBoat+1)%3;
    public bool Active => PlayerBoat>=0;
    public float Time {get;private set;}
    public bool Finished => elapsedAtFinish>0;
    public bool PlayerFirst {get;private set;}
    public float SplashLeft {get;private set;}
    public float CameHome => Finished?Time-elapsedAtFinish:0;
    float ours,theirs,elapsedAtFinish;
    bool usedPush,resolved;

    public void Reset()
    {
        PlayerBoat=-1;
        Time=ours=theirs=elapsedAtFinish=SplashLeft=0;
        usedPush=resolved=PlayerFirst=false;
    }

    public void StartRound(int colour)
    {
        Reset();
        PlayerBoat=colour;
    }

    public bool Push()
    {
        if(!Active || Finished || SplashLeft>0)return false;
        SplashLeft=.72f;
        return true;
    }

    // A single splash is enough to change the finish. A second makes a
    // fresh wake and sound without rewarding frantic tapping.
    public bool Step(float dt)
    {
        if(!Active)return false;
        Time+=dt;
        if(CameHome>3.25f) {Reset();return false;}
        if(Time<LaunchTime)return false;
        float running=Time-LaunchTime;
        float step=Mathf.Min(dt,running);
        ours+=step*.196f;
        theirs+=step*.215f;
        if(SplashLeft>0 && !usedPush)
        {
            ours+=Mathf.Min(step,SplashLeft)*.23f;
            if(SplashLeft<=step)usedPush=true;
        }
        if(!resolved && Mathf.Max(ours,theirs)>=1)
        {
            PlayerFirst=ours>theirs;
            resolved=true;
        }
        SplashLeft=Mathf.Max(0,SplashLeft-step);
        if(Finished || Mathf.Min(ours,theirs)<1)return false;
        elapsedAtFinish=Time;
        return true;
    }

    public Vector2 Point(int id)
    {
        float x=Berths[id], side=0;
        if(Active)
        {
            float f=Mathf.SmoothStep(0,1,Time/LaunchTime)*
                (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.48f,3.22f,CameHome)));
            bool us=id==PlayerBoat;
            bool idle=!us && id!=Rival;
            float to=idle?327:Mathf.Lerp(Start,Finish,us?ours:theirs);
            x=Mathf.Lerp(x,to,f);
            side=idle?0:(us?40:-40)*f;
        }
        return new Vector2(x,RainProps.WaterY(x)+side);
    }
}
