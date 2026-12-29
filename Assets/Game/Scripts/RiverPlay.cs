using UnityEngine;

public partial class AfterTheRain
{
    PaperRace Race=>props.race;
    float raceView;
    static readonly Vector2 Shore=new(914,1761);

    void Sail(int boat)
    {
        // Keep feet on the near bank so neither character stands on a sail.
        WalkTo(Shore,()=>{
            Visitor.LookAt(Town.Neighbours[Sheela]);
            Race.StartRound(boat);
            props.Float(state.lessMotion?0:clock,0);
            state.boatsSailed++;
            Sound(drop);
            Say(Sheela,"Race you to the flags! Tap the water to splash.");
            Save();
        });
    }

    bool TapRiver(Vector2 p)
    {
        int closest=-1;
        float distance=61;
        for(int i=0;i<3;i++)
        {
            float d=Vector2.Distance(p,Boat(i));
            if(d<distance){distance=d;closest=i;}
        }
        if(Race.Active && !Race.Finished)
        {
            var q=Unproject(p);
            if(closest<0 && (q.x<273 || q.x>1446 || Mathf.Abs(q.y-RainProps.WaterY(q.x))>105))return false;
            if(Race.Push())
            {
                rippleAt=props.BoatPoint(Race.PlayerBoat);
                rippleTime=state.lessMotion?0:.58f;
                Sound(drop);
                if(!state.lessMotion)Visitor.Greet();
            }
            return true;
        }
        if(closest<0)return false;
        Sail(closest);
        return true;
    }

    void RaceTick(float dt)
    {
        if(Race.Active && !Near(state.feet,Shore,252))Race.Reset();
        bool racing=Race.Active && Race.CameHome<2.35f;
        raceView=Mathf.MoveTowards(raceView,racing?1:0,dt*1.8f);
        if(Race.Active)
        {
            var sheela=Town.Neighbours[Sheela]+new Vector2(0,-95*Mathf.SmoothStep(0,1,raceView));
            friends[Sheela].Place(sheela,78);
        }
        else if(friends[Sheela].Feet!=Town.Neighbours[Sheela])friends[Sheela].Place(Town.Neighbours[Sheela],78);
        if(!Race.Step(dt))return;
        Say(Sheela,Race.PlayerFirst?"Your boat caught the wave! Race again?":"Mine got there first! Try a splash next time.");
        Vector2 winner=props.BoatPoint(Race.PlayerFirst?Race.PlayerBoat:Race.Rival);
        Celebrate(winner,28);
    }

    void RaceHints()
    {
        if(!Race.Active || Race.CameHome>2.35f)return;
        int us=Race.PlayerBoat,other=Race.Rival;
        Vector2 p=Boat(us);
        if(Race.Finished)
        {
            Beacon(Boat(Race.PlayerFirst?us:other)-Vector2.up*32);
            return;
        }
        Vector2 marker=p+new Vector2(0,45);
        Dot(marker,46,Gold);
        Portrait(marker,Player,44,Cream);
        if(Race.Time<PaperRace.LaunchTime || state.lessMotion)return;
        for(int side=0;side<2;side++)
        {
            var wake=Boat(side==0?us:other);
            bool boost=side==0 && Race.SplashLeft>.05f;
            for(int j=0;j<6;j++)
            {
                float t=(Race.Time*1.55f+j*.16667f)%1;
                Vector2 d=new(-37-(boost?121:68)*t,9+((j%2==0?13:-13)+10)*t);
                Dot(wake+d,(boost?16:9)*(1-t)+2,Cream);
            }
        }
    }
}
