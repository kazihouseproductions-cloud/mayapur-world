using UnityEngine;

public partial class AfterTheRain
{
    string message;
    float messageTime, burstTime, rippleTime;
    int speakerId;
    Vector2 burstAt, rippleAt;
    static readonly Vector2 Table=new(843,679), Pot=new(862,619), Pillow=new(482,777);

    static bool Near(Vector2 p,Vector2 q,float radius) => (p-q).sqrMagnitude<radius*radius;
    void Say(int friend,string line)
    {
        message=line;
        speakerId=friend;
        messageTime=4.4f;
        hintUntil=clock+9;
        friends[friend].Greet();
    }

    void Celebrate(Vector2 p)
    {
        burstTime=state.lessMotion?0:.85f;
        burstAt=p;
        Visitor.Greet();
        Sound(drop);
        props.Show(Here,state);
        Save();
    }

    void Tap(Vector2 p)
    {
        if(p.x<0 || p.x>Stage.W || p.y<0 || p.y>Stage.H) return;
        if(HandleHud(p)) return;
        if(mode==ViewMode.Map)
        {
            for(int i=0;i<Paths.Pins.Length;i++)
            {
                var pin=Paths.Pins[i];
                if(!Near(p,pin,79)) continue;
                Enter((Place)i);
                ChangeMode(ViewMode.Play);
                return;
            }
            // Blank map taps do nothing. Tapping your own portrait closes the map.
            if(Near(p,MapPosition,47)) ChangeMode(ViewMode.Play);
            return;
        }

        // Choose a verb by tapping its object. Walk up first, then act once.
        switch(Here)
        {
            case Place.Lane:
                for(int i=0;i<3;i++)
                    if(Near(p,props.BoatPoint(i)+Vector2.up*-16,52)) { Sail(i);return; }
                if(p.x>300 && p.x<1415 && Mathf.Abs(p.y-RainProps.WaterY(p.x))<39)
                {
                    int selected=0;
                    for(int b=1;b<3;b++)
                        if(Mathf.Abs(props.BoatPoint(b).x-p.x)<Mathf.Abs(props.BoatPoint(selected).x-p.x)) selected=b;
                    Sail(selected);
                    return;
                }
                if(Near(p,new(350,425),73) || Near(p,new(1088,575),74))
                {
                    int who=p.x<600?Sheela:Chiku;
                    WalkTo(who==Sheela?new(463,633):new(1042,725),()=>{
                        Sound(knock);
                        Say(who,who==Sheela?"I'm by the puddle. Tap a boat!":"Come find my secret pattern in Mayabon!");
                    });
                    return;
                }
                break;
            case Place.Forest:
                int choice = Near(p,Paths.Marks[2],106)?2:
                    Near(p,Paths.Marks[1],98) || Near(p,new(225,561),103)?1:
                    (p.x>938 && p.x<1442 && p.y<403) || Near(p,Paths.Marks[0],102)?0:-1;
                if(choice>=0)
                {
                    WalkTo(new Vector2(new[]{974f,529f,847f}[choice],441),()=>{
                        state.Discover(choice);
                        Visitor.LookAt(Paths.Marks[choice]);
                        Say(Chiku,"A "+state.Motif+"! Let's show Baagh.");
                        Celebrate(Paths.Marks[choice]);
                    });
                    return;
                }
                break;
            case Place.Yard:
                for(int i=0;i<3;i++)
                {
                    if(!Near(p,RainProps.Bowls[i]+new Vector2(0,-14),52)) continue;
                    int choiceIndex=i;
                    WalkTo(new(1059,781),()=>{
                        state.Paint(choiceIndex);
                        Visitor.LookAt(Pot);
                        Say(Baagh,state.pattern<0?"Find a pattern in Mayabon!":"Tap the pot to print your "+state.Motif+".");
                        Celebrate(Pot);
                    });
                    return;
                }
                if(Near(p,Pot,100))
                {
                    WalkTo(new(1060,762),()=>{
                        Visitor.LookAt(Pot);
                        if(state.Print())
                        {
                            Say(Baagh,state.HasGift?"Our "+state.Motif+" pot! Take it to Kumira.":"I remember that one. It's at tea!");
                            Celebrate(Pot);
                        }
                        else Say(Baagh,state.pattern<0?"What shapes can you find in Mayabon?":"Choose a paint bowl first.");
                        Sound(knock);
                    });
                    return;
                }
                break;
            case Place.Garden:
                if(!state.seated && Near(p,Pillow,80))
                {
                    WalkTo(new(450,728),()=>{
                        if(!state.brought) { Say(Kumira,"Could you bring a pot for our table?");return; }
                        state.seated=true;
                        Visitor.LookAt(new(637,701));
                        Celebrate(new(636,655));
                        seatTime=state.lessMotion ? 0:.57f;
                        Say(Kumira,"A seat for Baagh! Tap the teapot to call him.");
                    });
                    return;
                }
                if(Near(p,Table,145) || Near(p,new(1042,782),66))
                {
                    WalkTo(new(440,738),Tea);
                    return;
                }
                break;
        }
        for(int n=0;n<4;n++)
        {
            var f=friends[n];
            if(!f.Visible || !Near(p,f.Feet-new Vector2(0,.50f*f.Height),Mathf.Max(45,f.Height*.5f))) continue;
            int friend=n;
            WalkTo(f.Feet+new Vector2(f.Feet.x>820 ? -130 : 130,47),()=>{
                Visitor.LookAt(f.Feet-new Vector2(0,50));
                Say(friend,FriendLine(friend));
                Sound(knock);
            });
            return;
        }
        WalkTo(p);
        rippleAt=goal;
        rippleTime=state.lessMotion?0:.42f;
    }

    void Sail(int i)
    {
        var aim=props.BoatPoint(i);
        WalkTo(aim+new Vector2(48,39),()=>{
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
            Celebrate(new(1039,701));
            Say(Kumira,state.guest?"A new "+state.Motif+" for our table!":state.seated?"Let's call Baagh!":"A gift from Baagh? Let's make room for him.");
        }
        else if(!state.brought) Say(Kumira,"Can you and Baagh paint us a pot?");
        else if(!state.seated) Say(Kumira,"That spare cushion would make a lovely seat.");
        else if(!state.guest)
        {
            state.guest=true;
            guestTime=state.lessMotion?0:1.8f;
            friends[Baagh].Place(guestTime>0?new(1360,448):new(609,681),179);
            Say(Baagh,"You saved me a place! And our "+Outing.Patterns[state.servedPattern]+" pot!");
            friends[Kumira].Greet();
            Celebrate(Table);
        }
        else
        {
            friends[Baagh].Greet();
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
        friends[Baagh].Place(p,Mathf.Lerp(133,179,t));
        if(guestTime==0) {
            friends[Baagh].Greet();
            Celebrate(new(730,570));
        }
    }

    void TickEffects(float dt)
    {
        burstTime=Mathf.Max(0,burstTime-dt);
        rippleTime=Mathf.Max(0,rippleTime-dt);
    }
}