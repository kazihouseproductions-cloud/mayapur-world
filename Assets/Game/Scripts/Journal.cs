using UnityEngine;

// All drawing and hit tests share the same plate coordinates, including on wide phones.
public partial class AfterTheRain
{
    static readonly Color Cream=Stage.Colour("FFF9E8"), Ink=Stage.Colour("234637"), Gold=Stage.Colour("FFCA4F"),
        Forest=Stage.Colour("19654F"), Coral=Stage.Colour("E96547");
    readonly Rect mapButton = new Rect(1550,31,88,88), extraButton = new Rect(1446,31,88,88);
    readonly Rect continueButton=new Rect(654,465,364,89), settingsButton=new Rect(654,573,364,89);
    readonly Rect soundButton=new Rect(625,377,422,83), motionButton=new Rect(625,479,422,83);
    Rect guidance;
    GUIStyle titleStyle, hintStyle, buttonStyle;
    float highlight, hintUntil;

    static GUIStyle Style(int size,TextAnchor anchor,FontStyle weight)
    {
        return new GUIStyle(GUI.skin.label) {
            alignment=anchor, fontSize=size, fontStyle=weight, padding=new RectOffset(0,0,0,0),
            clipping=TextClipping.Clip,wordWrap=false
        };
    }

    static void Text(Rect rect,string line,GUIStyle style,Color color)
    {
        style.normal.textColor=color.gamma;
        GUI.Label(rect,line,style);
    }

    static Rect Around(Vector2 center,float size)=>new Rect(center.x-size/2,center.y-size/2,size,size);
    static void Fill(Rect rect, Color color, float corners=0)
        => GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,corners);
    static void Dot(Vector2 p,float size,Color color)=>Fill(Around(p,size),color,size*.5f);
    static void Ring(Vector2 p,float size,Color color,float width)
        => GUI.DrawTexture(Around(p,size),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,width,size*.5f);
    static void Line(Vector2 a,Vector2 b,float w,Color tint)
    {
        var old=GUI.matrix;
        Vector2 delta=b-a;
        GUI.matrix=old*Matrix4x4.TRS(a,Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg),Vector3.one);
        Fill(new Rect(-w*.5f,-w*.5f,delta.magnitude+w,w),tint,w*.5f);
        GUI.matrix=old;
    }

    static void Panel(Rect r,Color colour)
    {
        var bottom=r;bottom.y+=5;
        Fill(bottom,new Color(.15f,.14f,.07f,.18f),r.height*.5f);
        Fill(r,colour,r.height*.5f);
    }

    void Portrait(Vector2 center,int i,float d,Color border)
    {
        Dot(center+new Vector2(0,4),d,new Color(.10f,.11f,.08f,.2f));
        Dot(center,d,border);
        GUI.DrawTexture(Around(center,d-10),faces[i],ScaleMode.StretchToFill,true,0,Color.white,0,(d-10)*.5f);
    }

    void Spark(Vector2 center,float s,Color c)
    {
        Line(center-new Vector2(0,s),center+new Vector2(0,s),s*.28f,c);
        Line(center-new Vector2(s*.7f,0),center+new Vector2(s*.7f,0),s*.27f,c);
        Dot(center,s*.77f,c);
    }

    void MapIcon()
    {
        Panel(mapButton,Cream);
        var p=mapButton.center;
        for(int i=0;i<3;i++)
        {
            var a=p+new Vector2(-24+i*16, i==1?-18:-13);
            var b=p+new Vector2(-8+i*16, i==1?-13:-18);
            for(int j=0;j<=14;j++)
                Line(a+new Vector2(0,j*2),b+new Vector2(0,j*2),3,i==1?Stage.Colour("5E9D76"):Stage.Colour("A7CD84"));
        }
        Dot(p+new Vector2(2,-9),22,Coral);
        Line(p+new Vector2(2,-9),p+new Vector2(2,5),9,Coral);
        Dot(p+new Vector2(2,-9),8,Cream);
    }

    static void CloudIcon(Rect frame)
    {
        Panel(frame,Cream);
        var p=frame.center;
        var c=Stage.Colour("56A2BE");
        Dot(p+new Vector2(-14,4),24,c);
        Dot(p+new Vector2(0,-3),32,c);
        Dot(p+new Vector2(15,4),23,c);
        Fill(new Rect(p.x-14,p.y+3,29,13),c,3);
    }

    void CloseIcon()
    {
        Panel(mapButton,Cream);
        var p=mapButton.center;
        Line(p-new Vector2(13,13),p+new Vector2(13,13),6,Ink);
        Line(p-new Vector2(-13,13),p+new Vector2(-13,13),6,Ink);
    }

    string Hint()
    {
        if(mode==ViewMode.Map) return "Tap a friend to visit.";
        if(messageTime>0) return message;
        if(Here==Place.Lane)
        {
            if(state.guest) return "Everyone came to tea! Race a boat?";
            if(state.boatsSailed==0) return "Tap a paper boat to send it sailing.";
            if(state.Next==Place.Forest) return "Find Chiku on the map.";
            return state.Next==Place.Yard?"Show Baagh your "+state.Motif+".":"Tea is waiting in the garden!";
        }
        if(Here==Place.Forest)
        {
            if(state.pattern>=0) return "Show Baagh your "+state.Motif+" or pick another.";
            return "Choose a leaf, flower or firefly.";
        }
        if(Here==Place.Yard)
        {
            if(state.pattern<0) return "Find a pattern in Mayabon.";
            if(state.paint<0) return "Choose a bowl of paint.";
            if(!state.printed) return "Tap the pot to print your "+state.Motif+".";
            if(state.HasGift) return "Bring your pot to Kumira.";
            return "I remember that "+state.Motif+"! Try another colour?";
        }
        if(state.HasGift) return "Tap the table to set down your pot.";
        if(!state.brought) return "Bring a painted pot for tea.";
        if(!state.seated) return "Find a cushion for one more friend.";
        if(!state.guest) return "Tap the teapot to call Baagh.";
        return "There's room for everyone!";
    }

    void Guide()
    {
        string sentence=Hint();
        bool brief=mode==ViewMode.Play && messageTime<=0 && clock>hintUntil;
        int who=mode==ViewMode.Map ? (int)state.Next :
            messageTime>0 ? speakerId : (int)Here;
        string name=mode==ViewMode.Map ? Paths.Names[who] : Paths.Names[(int)Here];
        float w=Mathf.Min(1035,Mathf.Max(365,hintStyle.CalcSize(new GUIContent(sentence)).x+135));
        guidance=new Rect(32,29,brief?94:w,94);
        Panel(guidance,Cream);
        Portrait(new Vector2(80,76),who,77,Color.white);
        if(brief) return;
        Text(new Rect(133,40,w-116,29),name,titleStyle,Forest);
        Text(new Rect(133,68,w-112,39),sentence,hintStyle,Ink);
    }

    void Beacon(Vector2 p)
    {
        float wave=state.lessMotion?0:Mathf.Sin(clock*3.5f);
        Vector2 q=p-new Vector2(0,26+wave*6);
        Dot(q,39,new Color(1,1,1,.4f));
        Dot(q,29,Gold);
        Spark(q,9,Color.white);
    }

    void Hints()
    {
        if(Here==Place.Forest)
        {
            for(int i=0;i<3;i++)
            {
                var m=Paths.Marks[i];
                if(state.pattern==i) Ring(m,64,Cream,4);
                Beacon(m);
            }
        }
        if(Here==Place.Yard && !state.printed)
        {
            if(state.paint<0) for(int i=0;i<3;i++) Beacon(RainProps.Bowls[i]+new Vector2(0,-35));
            else if(state.pattern>=0) Beacon(Pot+new Vector2(0,-83));
        }
        if(Here==Place.Garden)
        {
            if(state.HasGift || state.brought && state.seated && !state.guest) Beacon(Table+new Vector2(0,-75));
            else if(state.brought && !state.seated) Beacon(Pillow+new Vector2(0,-27));
        }
        if(Here==Place.Lane && state.boatsSailed==0) Beacon(props.BoatPoint(0)+new Vector2(0,-39));
        bool next=Here!=state.Next && (!state.guest || state.HasGift || !state.printed) && (Here!=Place.Lane || state.boatsSailed>0);
        if(next || highlight>clock)
        {
            Dot(mapButton.center+new Vector2(30,-32),25,Coral);
            Dot(mapButton.center+new Vector2(30,-32),11,Cream);
        }
        if(burstTime>0)
            for(int i=0;i<10;i++)
            {
                float t=1-burstTime/.85f;
                float theta=i*2.4f;
                var d=new Vector2(Mathf.Cos(theta),Mathf.Sin(theta));
                Spark(burstAt+d*(34+95*t)-Vector2.up*t*38,(1-t)*11+1,i%2==0?Gold:Cream);
            }
        if(rippleTime>0)
        {
            var c=Cream;c.a=Mathf.Clamp01(rippleTime*2);
            Ring(rippleAt,Mathf.Max(12,101-rippleTime*140),c,3);
        }
    }

    void DrawMap()
    {
        float f=Mathf.SmoothStep(0,1,mapWeight);
        var old=GUI.color;
        GUI.color=new Color(1,1,1,f);
        var matrix=GUI.matrix;
        GUI.matrix=matrix*Matrix4x4.TRS(MapPosition,Quaternion.identity,Vector3.one*(1+(1-f)*.23f))*Matrix4x4.Translate(-MapPosition);
        GUI.DrawTexture(new Rect(0,0,Stage.W,Stage.H),artwork[4]);
        GUI.matrix=matrix;
        if(f>.9f)
        {
            for(int i=0;i<Paths.Pins.Length;i++)
            {
                Vector2 pos=Paths.Pins[i];
                bool next=i==(int)state.Next;
                if(next) Ring(pos,117,Cream,3);
                Portrait(pos,i,103,next?Gold:Cream);
            }
            Portrait(MapPosition,Player,86,Forest);
        }
        GUI.color=old;
    }

    void WideButton(Rect r,string label,Color back,Color type)
    {
        Panel(r,back);
        Text(r,label,buttonStyle,type);
    }

    void DrawMenu()
    {
        string heading=settings?"Settings":"Mayapur World";
        var rect=new Rect(230,settings?241:295,1212,126);
        Text(rect,heading,menuStyle,Ink);
        if(!settings)
        {
            WideButton(continueButton,"Continue",Forest,Cream);
            WideButton(settingsButton,"Settings",Cream,Ink);
            return;
        }
        WideButton(soundButton,state.quiet?"Sound off":"Sound on",Cream,Ink);
        WideButton(motionButton,state.lessMotion?"Reduced motion":"Full motion",Cream,Ink);
        WideButton(new(654,601,364,89),"Done",Forest,Cream);
    }

    GUIStyle menuStyle;
    void OnGUI()
    {
        if(Event.current.type!=EventType.Repaint || state==null || props==null) return;
        if(hintStyle==null)
        {
            titleStyle=Style(21,TextAnchor.MiddleLeft,FontStyle.Bold);
            hintStyle=Style(26,TextAnchor.MiddleLeft,FontStyle.Normal);
            buttonStyle=Style(34,TextAnchor.MiddleCenter,FontStyle.Bold);
            menuStyle=Style(75,TextAnchor.MiddleCenter,FontStyle.Bold);
        }
        var old=GUI.matrix;
        var canvas=Matrix4x4.TRS(Margin,Quaternion.identity,new Vector3(Scale,Scale,1));
        GUI.matrix=canvas;
        if(mapWeight>0) DrawMap();
        if(lift<.55f)
        {
            if(mode==ViewMode.Play && mapWeight<.05f)
            {
                Guide();
                MapIcon();
                Hints();
            }
            if(mode==ViewMode.Map && mapWeight>.95f)
            {
                Guide();
                CloseIcon();
                CloudIcon(extraButton);
            }
        }
        GUI.matrix=old;
        var offset=Margin;
        if(offset.x>.1f)
        {
            Fill(new Rect(0,0,offset.x,Screen.height),Ink);
            Fill(new Rect(Screen.width-offset.x,0,offset.x,Screen.height),Ink);
        }
        if(offset.y>.1f)
        {
            Fill(new Rect(0,0,Screen.width,offset.y),Ink);
            Fill(new Rect(0,Screen.height-offset.y,Screen.width,offset.y),Ink);
        }
        clouds.Draw();
        if(mode==ViewMode.Clouds && lift>.76f)
        {
            GUI.matrix=canvas;
            DrawMenu();
            GUI.matrix=old;
        }
        else if(mode==ViewMode.Play) input.Draw();
    }

    bool HandleHud(Vector2 p)
    {
        if(mode==ViewMode.Clouds)
        {
            if(settings)
            {
                if(soundButton.Contains(p)) {state.quiet=!state.quiet; Sound(drop); Save();}
                else if(motionButton.Contains(p)) {state.lessMotion=!state.lessMotion;Save();}
                else if(new Rect(654,601,364,89).Contains(p)) settings=false;
            }
            else if(continueButton.Contains(p)) ChangeMode(ViewMode.Map);
            else if(settingsButton.Contains(p)) settings=true;
            return true;
        }
        if(mapButton.Contains(p)) {Back();return true;}
        if(mode==ViewMode.Map && extraButton.Contains(p)) {Zoom(1);return true;}
        if(guidance.Contains(p))
        {
            if(mode==ViewMode.Map) Tap(Paths.Pins[(int)state.Next]);
            else {
                hintUntil=clock+7;
                highlight=clock+3;
                messageTime=0;
                friends[(int)Here].Greet();
                Sound(drop);
            }
            return true;
        }
        return false;
    }
}