using UnityEngine;

public partial class AfterTheRain
{
    LilyGame Lilies=>props.lilies;
    bool AtWater=>Town.Inside(state.feet)<0 && Near(state.feet,Shore,494);
    bool ByGarland=>LilyGame.Valid(state.lilies) && Near(state.feet,Town.Table,435);
    static readonly Rect Encore=new(1038,784,94,94);
    Vector2 FlowerPoint(int i)=>ScreenAt(LilyGame.Pad(i),18);
    static readonly Rect TeaInvite=new(522,784,100,94);
    float garlandWave;
    bool OfferTea=>Lilies.Turn==LilyGame.Phase.Bow || !Lilies.Showing;

    void ResetLilies()
    {
        Lilies.Reset();
        garlandWave=0;
        props.PondFrame(clock,state.lessMotion);
    }

    void PlayAgain()
    {
        CancelWalk();
        Lilies.Recall(state.lilies);
        Visitor.LookAt(Town.Neighbours[Sheela]);
        Say(Sheela,"I remember! Watch my boat.");
        Sound(swish);
    }

    bool TryLily(Vector2 p)
    {
        if(ByGarland && Near(p,ScreenAt(RainProps.Garland,132),179))
        {
            Visitor.LookAt(RainProps.Garland);
            garlandWave=1.65f;
            Say(Kumira,"I hung your flowers in the order you played!");
            Sound(swish);
            return true;
        }
        if(Race.Active || !AtWater)return false;
        bool knows=LilyGame.Valid(state.lilies);
        if(knows && OfferTea && TeaInvite.Contains(p))
        {
            Enter(Place.Garden);
            garlandWave=1.65f;
            Say(Kumira,"I saved your flowers for our tea party!");
            Sound(swish);
            return true;
        }
        if(knows && (Encore.Contains(p) || Near(p,Project(friends[Sheela].Feet,38),47)))
        {
            PlayAgain();
            return true;
        }
        for(int i=0;i<3;i++)
        {
            if(!Near(p,FlowerPoint(i),70))continue;
            CancelWalk();
            if(!Lilies.Add(i))return true;
            Visitor.LookAt(LilyGame.Pad(i));
            Sound(drop);
            if(Lilies.Picks.Length==1)
                Say(Sheela,"A little fish! Pick two more flowers.");
            else if(Lilies.Picks.Length==2)
                Say(Sheela,"One more! Try the same flower twice.");
            else
            {
                state.lilies=Lilies.Picks;
                props.Show(state);
                Say(Sheela,"Watch the fish. Then it’s my turn!");
                Save();
            }
            return true;
        }
        return false;
    }

    void LilyTick(float dt)
    {
        if(Lilies.Showing && (!AtWater || Race.Active))Lilies.Reset();
        garlandWave=Mathf.Max(0,garlandWave-dt);
        var before=Lilies.Turn;
        if(Lilies.Tick(dt))
        {
            Sound(Lilies.Reply?knock:drop);
            if(!state.lessMotion)friends[Lilies.Reply?Sheela:Player].Greet();
        }
        if(before!=Lilies.Turn && Lilies.Turn==LilyGame.Phase.Invite)
            Say(Sheela,"My turn! Can my boat do that?");
        if(before!=Lilies.Turn && Lilies.Turn==LilyGame.Phase.Bow)
        {
            bool spins=state.lilies[0]==state.lilies[1] || state.lilies[1]==state.lilies[2];
            Say(Sheela,Lilies.Family?"Look! The whole family joined us!":
                spins?"A flip! What if you tap one flower three times?":"Kumira made something with our flowers!");
            Celebrate(LilyGame.Pad(Lilies.LastHit),53);
        }
        props.PondFrame(clock,state.lessMotion);
    }

    void FlowerIcon(Vector2 p,int kind,float d)
    {
        int count=RainProps.PetalCount(kind);
        var ink=Stage.Colour(RainProps.Petals[kind]);
        for(int j=0;j<count;j++)
        {
            float a=Mathf.PI*(.5f+j*2f/count);
            Dot(p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(d*.30f),d*(kind==1?.31f:.45f),ink);
        }
        Dot(p,d*.35f,Stage.Colour("FFECA5"));
        Dot(p,d*.21f,Stage.Colour("D88C28"));
    }

    void LilyHints()
    {
        if(ByGarland && garlandWave>0)
        {
            int n=2-(int)(garlandWave/.56f);
            Beacon(ScreenAt(RainProps.Garland+Vector2.right*((n-1)*85),187));
        }
        if(!AtWater || Race.Active || bagOpen)return;
        if(Lilies.Flying && !state.lessMotion)
        {
            // A short spray connects an airborne fish to the water below it.
            for(int j=1;j<=9;j++)
            {
                float t=Lilies.Progress-j*.054f;
                if(t<0)break;
                Vector3 q=Lilies.FlightPoint(t);
                float h=Mathf.Max(6,q.y-1.38f*j*j);
                var at=ScreenAt(new(q.x,-q.z),h)+Vector2.right*(j%2==0?6:-8);
                Dot(at,18-j,Stage.Colour("31BFE2"));
                Dot(at,14-j,Cream);
            }
        }
        for(int i=0;i<3;i++)
        {
            var pos=FlowerPoint(i);
            if(!Lilies.Showing && !LilyGame.Valid(state.lilies) && i==1)Beacon(pos-new Vector2(0,30));
            if(Lilies.Flying && Lilies.Target==i)Ring(pos,117,Cream,5);
            if(Lilies.LastHit==i && Lilies.Ripple>0 && !state.lessMotion)
            {
                float f=Lilies.Ripple/.52f;
                Ring(pos,115+(1-f)*79,new Color(1,1,1,f),4);
                for(int j=0;j<7;j++)
                {
                    float a=Mathf.PI*(.07f+j*.142f);
                    Dot(pos+new Vector2(Mathf.Cos(a)*128*(1-f),-Mathf.Sin(a)*104*4*f*(1-f)),3+f*11,Cream);
                }
            }
        }
        bool knows=LilyGame.Valid(state.lilies);
        if(!knows && !Lilies.Showing)return;
        bool memory=!Lilies.Showing;
        string order=memory?state.lilies:Lilies.Picks;
        Panel(new Rect(637,784,380,94),Cream);
        Portrait(new Vector2(690,831),Lilies.Reply || memory?Sheela:Player,76,Gold);
        for(int i=0;i<3;i++)
        {
            Vector2 p=new(785+84*i,831);
            Dot(p,69,Stage.Colour("E7EACA"));
            if(i<order.Length)FlowerIcon(p,order[i]-'0',54);
            if(Lilies.Flying && Lilies.Landed==i)Ring(p,75,Forest,5);
        }
        if(!knows)return;
        if(OfferTea)
        {
            Portrait(TeaInvite.center,Kumira,94,Gold);
            var p=TeaInvite.center+new Vector2(35,30);
            Dot(p,44,Cream);
            FlowerIcon(p,order[0]-'0',37);
        }
        Panel(Encore,Gold);
        Vector2 c=Encore.center;
        for(int j=0;j<16;j++)
        {
            float t=j*.316f;
            Dot(c+new Vector2(Mathf.Cos(t),Mathf.Sin(t))*23,9,Ink);
        }
        Line(c+new Vector2(13,-22),c+new Vector2(-1,-31),8,Ink);
        Line(c+new Vector2(13,-22),c+new Vector2(2,-11),8,Ink);
    }
}
