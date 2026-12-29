using UnityEngine;

public partial class AfterTheRain
{
    string message;
    float messageTime, burstTime, rippleTime;
    int speakerId;
    Vector2 burstAt, rippleAt;
    static readonly Vector2 Table=Town.Table, Pot=Town.Workshop, Pillow=Town.Tea(new(482,794));
    static Vector2 Bowl(int i)=>Town.Yard(RainProps.Bowls[i]);
    Vector2 Motif(int i)=>Project(Town.Marks[i],Town.MarkHeight[i]);
    Vector2 Boat(int i)=>Project(props.BoatPoint(i),13);
    Vector2 Door(int i)=>Project(Town.Homes[i].door,i==0?107:i==1?74:78);

    static bool Near(Vector2 p,Vector2 q,float radius) => (p-q).sqrMagnitude<radius*radius;
    void Say(int friend,string line)
    {
        message=line;
        speakerId=friend;
        messageTime=4.4f;
        hintUntil=clock+9;
        friends[friend].Greet();
    }

    float burstHeight;
    void Celebrate(Vector2 p,float height=32)
    {
        burstTime=state.lessMotion?0:.85f;
        burstAt=p;burstHeight=height;
        Visitor.Greet();
        Sound(drop);
        props.Show(state);
        Save();
    }

    void Tap(Vector2 p)
    {
        if(p.x<0 || p.x>Stage.W || p.y<0 || p.y>Stage.H) return;
        if(mapButton.Contains(p) && mode!=ViewMode.Clouds){Back();return;}
        if(!Free && (mapWeight<1 || (mode==ViewMode.Clouds ? lift<1 : lift>0)))return;
        if(HandleHud(p)) return;
        if(mode==ViewMode.Map)
        {
            for(int i=0;i<Town.Pins.Length;i++)
            {
                var pin=PinAt(i);
                if(!Near(p,pin,57)) continue;
                Enter((Place)i);
                ChangeMode(ViewMode.Play);
                return;
            }
            // Blank map taps do nothing. Tapping your own portrait closes the map.
            if(Near(p,MapPosition,47)) ChangeMode(ViewMode.Play);
            return;
        }

        if(TrySupper(p))return;
        int room=Town.Inside(state.feet);
        if(room==1)
        {
            // Tap any tread. Walk up to the correct end, then follow the flight
            // continuously. A stick gesture can interrupt or reverse the trip.
            var low=StairPoint(0); var line=StairPoint(1)-low;
            var hit=low+line*Mathf.Clamp01(Vector2.Dot(p-low,line)/Mathf.Max(1,line.sqrMagnitude));
            if(Near(p,hit,75))
            {
                bool high=town.Upper;
                if(Town.OnStair(state.feet)) WalkTo(Town.Stair(!high));
                else WalkTo(Town.Stair(high),()=>WalkTo(Town.Stair(!high)));
                return;
            }
            if(town.Upper) {WalkTo(Unproject(p));return;}
        }
        if(room<0 && Near(p,Project(Town.Wheel,244),204*Stage.W/span))
        {
            WalkTo(Town.Wheel+new Vector2(0,126),()=>{
                rideSpeed=55;
                Celebrate(Town.Wheel,254);
            });
            return;
        }
        if(room<0)
        {
            // Test the projected position of the actual prop, never a fixed screen rectangle.
            for(int i=0;i<3;i++)
            {
                int n=i;
                if(Near(p,Boat(i),50)) {Sail(i);return;}
                if(Near(p,Motif(i),72))
                {
                    WalkTo(Town.Marks[i]+new Vector2(0,71),()=>{
                        state.Discover(n);
                        Visitor.LookAt(Town.Marks[n]);
                        Say(Chiku,"A "+state.Motif+"! Let's show Baagh.");
                        Celebrate(Town.Marks[n],Town.MarkHeight[n]);
                    });
                    return;
                }
                if(Near(p,Project(Bowl(i),7),Mathf.Min(48,17*Stage.W/span)))
                {
                    WalkTo(Town.Yard(new(1059,781)),()=>{
                        state.Paint(n);
                        Visitor.LookAt(Pot);
                        Say(Baagh,state.pattern<0?"Find a pattern in Mayabon!":"Tap the pot to print your "+state.Motif+".");
                        Celebrate(Pot,46);
                    });
                    return;
                }
            }
            if(Near(p,Project(Pot,39),Mathf.Max(36,32*Stage.W/span)))
            {
                WalkTo(Town.Yard(new(1060,762)),()=>{
                    Visitor.LookAt(Pot);
                    if(state.Print())
                    {
                        Say(Baagh,state.HasGift?"Our "+state.Motif+" pot! Take it to Kumira.":"I remember that one. It's at tea!");
                        Celebrate(Pot,47);
                    }
                    else Say(Baagh,state.pattern<0?"What shapes can you find in Mayabon?":"Choose a paint bowl first.");
                    Sound(knock);
                });
                return;
            }
            if(!state.seated && Near(p,Project(Pillow,8),Mathf.Max(43,33*Stage.W/span)))
            {
                WalkTo(Town.Tea(new(450,728)),()=>{
                    if(!state.brought) { Say(Kumira,"Could you bring a pot for our table?");return; }
                    state.seated=true;
                    Visitor.LookAt(Town.Tea(new(637,701)));
                    Celebrate(Town.Tea(new(636,655)));
                    seatTime=state.lessMotion ? 0:.57f;
                    Say(Kumira,"A seat for Baagh! Tap the teapot to call him.");
                });
                return;
            }
            if(Near(p,Project(Table,41),72*Stage.W/span) || state.brought && Near(p,Project(Town.Tea(new(1039,801)),21),46))
            {
                WalkTo(Town.Tea(new(539,738)),Tea);
                return;
            }
            for(int n=0;n<4;n++)
            {
                var f=friends[n];
                if(!Near(p,Project(f.Feet,38),Mathf.Max(43,36*Stage.W/span)))continue;
                int friend=n;
                WalkTo(f.Feet+new Vector2(f.Feet.x>state.feet.x?-61:61,37),()=>{
                    Visitor.LookAt(f.Feet);
                    Say(friend,FriendLine(friend));
                    Sound(knock);
                });
                return;
            }
        }
        var ground=Unproject(p);
        for(int i=0;i<Town.Homes.Length;i++)
        {
            var house=Town.Homes[i];
            var entry=house.At(i==0?201:0,i==0?265:243);
            if(room<0 && (Near(p,Door(i),Mathf.Max(50,61*Stage.W/span)) ||
                i<2 && Near(p,Project(entry),Mathf.Max(45,58*Stage.W/span))))
            {
                WalkTo(i==SupperView.Kitchen?house.At(-142,71):house.center,()=>Sound(knock));
                return;
            }
            if(room==i && Near(p,Project(house.door),Mathf.Max(55,46*Stage.W/span)))
            {
                WalkTo(i==0?house.At(201,330):house.door+house.front*160);
                return;
            }
        }
        WalkTo(ground);
        rippleAt=goal;
        rippleTime=state.lessMotion?0:.42f;
    }

    void Sail(int i)
    {
        var aim=props.BoatPoint(i);
        WalkTo(aim+new Vector2(48,51),()=>{
            Visitor.LookAt(aim);
            props.Launch(i);
            rippleAt=aim;
            rippleTime=.55f;
            state.boatsSailed++;
            Sound(drop);
            Say(Sheela,state.boatsSailed==1 ? "It floats! Can you send the others?" : "One more race?");
            Save();
        });
    }

    string FriendLine(int friend)
    {
        switch(friend)
        {
            case Sheela: return state.boatsSailed==0?"Tap a boat. I'll cheer!":"Remember our race? Let's go again!";
            case Chiku: return state.pattern<0?"Look for a glow by the big tree.":"You found a "+state.Motif+". Shall we try another?";
            case Baagh:
                if(state.guest && state.servedPattern==state.pattern)
                    return "I remember our "+state.Motif+". Let's paint again!";
                if(state.printed) return "I love our "+state.Motif+" in "+Outing.Paints[state.paint]+"!";
                return state.pattern<0?"Bring me a pattern from Mayabon.":"A "+state.Motif+"! Which colour shall we try?";
            default: return state.guest?"We made room for everyone!":"I saved you a seat at tea.";
        }
    }

    void Tea()
    {
        Visitor.LookAt(Table);
        if(state.Give())
        {
            Celebrate(Town.Tea(new(1039,801)));
            Say(Kumira,state.guest?"A new "+state.Motif+" for our table!":state.seated?"Let's call Baagh!":"A gift from Baagh? Let's make room for him.");
        }
        else if(!state.brought) Say(Kumira,"Can you and Baagh paint us a pot?");
        else if(!state.seated) Say(Kumira,"That spare cushion would make a lovely seat.");
        else if(!state.guest)
        {
            state.guest=true;
            guestTime=state.lessMotion?0:1.8f;
            guest.Place(Town.Tea(guestTime>0?new(1360,448):new(609,681)),78);
            Say(Baagh,"You saved me a place! And our "+Outing.Patterns[state.servedPattern]+" pot!");
            friends[Kumira].Greet();
            Celebrate(Table);
        }
        else
        {
            guest.Greet();
            Say(Kumira,"All together! Another cup?");
            Celebrate(Table);
        }
    }

    void TeaAnimation(float dt)
    {
        if(seatTime>0)
        {
            seatTime=Mathf.Max(0,seatTime-dt);
            props.Seat(Mathf.SmoothStep(0,1,1-seatTime/.57f));
        }
        if(guestTime<=0) return;
        guestTime=Mathf.Max(0,guestTime-dt);
        float t=Mathf.SmoothStep(0,1,1-guestTime/1.8f);
        Vector2 p=Vector2.Lerp(new(1360,448),new(609,681),t);
        p.y-=95*Mathf.Sin(t*Mathf.PI)+Mathf.Abs(Mathf.Sin(t*Mathf.PI*6))*11;
        guest.Place(Town.Tea(p),78);
        if(guestTime==0) {
            guest.Greet();
            Celebrate(Town.Tea(new(730,570)));
        }
    }

    void TickEffects(float dt)
    {
        burstTime=Mathf.Max(0,burstTime-dt);
        rippleTime=Mathf.Max(0,rippleTime-dt);
    }
}
