using UnityEngine;

// 0, 1 and 2 are lily positions from left to right. Repeating a flower
// is deliberate: the fish flips in place instead of crossing the stream.
public sealed class LilyGame
{
    public const int Steps=3;
    const float Flight=.62f, Beat=.78f;
    public enum Phase { Waiting, Fish, Invite, Sheela, Bow }
    public Phase Turn { get; private set; }
    public string Picks { get; private set; }="";
    public int Landed { get; private set; }
    public bool Showing => Turn!=Phase.Waiting || Picks.Length>0;
    public bool Flying => Turn==Phase.Fish || Turn==Phase.Sheela;
    public bool Reply => Turn==Phase.Invite || Turn==Phase.Sheela || Turn==Phase.Bow;
    public int Target => Flying ? Picks[Landed]-'0' : -1;
    public int Previous => Landed==0 ? -1 : Picks[Landed-1]-'0';
    public float Progress => Mathf.Clamp01(elapsed/Flight);
    public bool Family => Picks.Length==Steps && Picks[0]==Picks[1] && Picks[0]==Picks[2];
    public bool Flip => Flying && Target==Previous;
    public int LastHit {get;private set;}=-1;
    public float Ripple {get;private set;}
    float elapsed;
    bool landed;

    public static Vector2 Pad(int n)
    {
        float x=570+320*n;
        return new Vector2(x,RainProps.WaterY(x)+(n==1?-31:24));
    }

    // The fish, Sheela's boat and the water drops follow the same arc.
    public Vector3 FlightPoint(float t)
    {
        Vector2 a=From, b=Pad(Target);
        float arc=Flip?202:Mathf.Min(191,94+Mathf.Abs(b.x-a.x)*.16f);
        return Town.XYZ(Vector2.Lerp(a,b,t),44+4*t*(1-t)*arc);
    }
    public Vector2 From=>Previous<0?Town.Neighbours[0]+new Vector2(0,Reply?42:115):Pad(Previous);

    public static bool Valid(string path)
    {
        if(path==null || path.Length!=Steps)return false;
        foreach(char c in path)if(c<'0'||c>'2')return false;
        return true;
    }

    public void Reset()
    {
        Picks="";
        Turn=Phase.Waiting;
        LastHit=-1;
        Ripple=elapsed=0;
        Landed=0;
        landed=false;
    }

    public bool Add(int pad)
    {
        if(pad<0 || pad>=Steps)return false;
        if(Reply)Reset();
        if(Picks.Length==Steps)return false;
        Picks+=(char)('0'+pad);
        if(!Flying)Begin(Phase.Fish);
        return true;
    }

    public void Recall(string path)
    {
        if(!Valid(path))return;
        Reset();
        Picks=path;
        Begin(Phase.Invite);
    }

    void Begin(Phase turn)
    {
        elapsed=0;
        landed=false;
        Turn=turn;
    }

    // Returns true once per landing. The caller handles the sound, animation
    // and saving. No timers run while the map or cloud menu is open.
    public bool Tick(float dt)
    {
        Ripple=Mathf.Max(0,Ripple-dt);
        if(Turn==Phase.Waiting)return false;
        elapsed+=dt;
        if(Turn==Phase.Invite)
        {
            if(elapsed>=.67f){Landed=0;Begin(Phase.Sheela);}
            return false;
        }
        if(Turn==Phase.Bow)
        {
            if(elapsed>=1.75f)Reset();
            return false;
        }
        if(!landed && elapsed>=Flight)
        {
            LastHit=Target;
            Ripple=.52f;
            landed=true;
            return true;
        }
        if(elapsed<Beat)return false;
        Landed++;
        if(Landed<Picks.Length)Begin(Turn);
        else if(Landed<Steps)Begin(Phase.Waiting);
        else Begin(Turn==Phase.Fish?Phase.Invite:Phase.Bow);
        return false;
    }
}
