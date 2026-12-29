using UnityEngine;

// One reversible, player-anchored trip between the neighbourhood and its map.
// The camera stays on the modelled side of the characters throughout.
public partial class AfterTheRain
{
    Vector2 focus, focusRate;
    float span,spanRate,headingAngle,headingRate,tilt=Stage.Tilt,tiltRate,level,levelRate,peek;
    Vector3 VisitorAnchor=>Visitor.root.position+Vector3.up*36;
    Vector2 ScreenAt(Vector2 p,float h)
    {
        var q=view.WorldToScreenPoint(Town.XYZ(p,h));
        return (new Vector2(q.x,Screen.height-q.y)-Margin)/Scale;
    }
    Vector2 StairPoint(float t)=>ScreenAt(Town.Homes[1].At(-141,72-140*t),6+t*126);
    Vector2 VisitorPoint()=>ScreenAt(state.feet,Visitor.root.position.y+36);
    bool Free => mode==ViewMode.Play && mapWeight==0 && lift==0;
    static readonly Vector2 CanvasCentre=new(Stage.W/2,Stage.H/2);

    static float Ease(float t) => t*t*t*(10+t*(-15+6*t));
    float TravelAmount => Ease(mapWeight);

    Vector2 Project(Vector2 feet,float height=0)
    {
        var p=view.WorldToScreenPoint(Town.Ground(feet)+Vector3.up*height);
        return (new Vector2(p.x,Screen.height-p.y)-Margin)/Scale;
    }

    Vector2 Unproject(Vector2 pixel)
    {
        Vector2 xy=Margin+pixel*Scale;
        var ray=view.ScreenPointToRay(new(xy.x,Screen.height-xy.y,0));
        if(town.Upper) { Vector3 high=ray.GetPoint((132-ray.origin.y)/ray.direction.y);return new(high.x,-high.z); }
        Vector3 hit=ray.GetPoint(-ray.origin.y/ray.direction.y);
        for(int i=0;i<2;i++)
            hit=ray.GetPoint((Town.Height(new(hit.x,-hit.z))-ray.origin.y)/ray.direction.y);
        return new(hit.x,-hit.z);
    }

    // The camera eases closer near small props, then widens naturally on a path.
    void Follow(float dt,bool snap=false)
    {
        var p=state.feet;
        float width=1180;
        Vector2 bias=Vector2.zero;
        float Weight(Vector2 at,float inner,float outer) =>
            1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(inner,outer,Vector2.Distance(p,at)));
        float lane=Weight(new(844,1666),435,945);
        width=Mathf.Lerp(width,1740,lane);
        bias=(new Vector2(836,1610)-p)*.49f*lane;
        float woods=Weight(Town.Woods+new Vector2(-793,966),499,960);
        width=Mathf.Lerp(width,1248,woods);
        bias+=new Vector2(76,0)*woods;
        float yard=Weight(Town.Workshop,165,467);
        width=Mathf.Lerp(width,708,yard);
        bias+=(Town.Workshop-p)*.58f*yard;
        float tea=Weight(Town.Table,185,525);
        width=Mathf.Lerp(width,885,tea);
        bias+=(Town.Table-p)*.58f*tea;
        float fair=Weight(Town.Wheel,198,542);
        width=Mathf.Lerp(width,1400,fair);
        bias+=(Town.Wheel-p)*.28f*fair;
        float farm=Weight(SupperView.Farm,355,650);
        width=Mathf.Lerp(width,998,farm);
        bias=Vector2.Lerp(bias,(SupperView.Farm-p)*.93f,farm);
        int room=Town.Inside(p);
        if(room>=0)
        {
            width=751;
            bias=(Town.Homes[room].center-p)*.54f;
        }
        float rise=Mathf.Lerp(.14f,.291f,lane);
        rise=Mathf.Lerp(rise,.228f+.055f*Mathf.InverseLerp(921,1216,p.y-Town.Woods.y),woods);
        rise=Mathf.Lerp(rise,.245f,yard);
        rise=Mathf.Lerp(rise,.245f,tea);
        rise=Mathf.Lerp(rise,.249f,fair);
        rise=Mathf.Lerp(rise,.057f,farm);
        if(room>=0)rise=.061f;
        if(room==SupperView.Kitchen)bias=(Town.Homes[room].center-p)*.85f;
        float port=Weight(Town.School,180,554);
        rise=Mathf.Lerp(rise,.014f,port);
        width=Mathf.Lerp(width,1660,port);
        float bridge=0;
        foreach(var crossing in Town.Crossings)bridge=Mathf.Max(bridge,Weight(crossing,242,595));
        // Lead into a crossing and gently turn toward the side of an obstruction.
        // Clamp the orbit so the faces remain in the authored three-quarter view.
        float cover=town.LookAround(p,out float side,out bool tree);
        if(room>=0)cover=0;
        cover*=1-Mathf.Max(fair,Mathf.Max(tea,yard));
        float angle=Mathf.Lerp(-14,0,lane);
        angle=Mathf.Lerp(angle,-19,bridge);
        angle=Mathf.Lerp(angle,-17,yard);
        angle=Mathf.Lerp(angle,0,tea);
        angle=Mathf.Lerp(angle,-9,woods);
        if(room>=0)angle=room==2?-16:-9;
        angle=Mathf.Lerp(angle,-33,port);
        angle=Mathf.Lerp(angle,side*(tree?32:29),cover);
        rise=Mathf.Lerp(rise,.11f,cover);
        float pitch=Mathf.Lerp(room>=0?38:Stage.Tilt+bridge*5+port*8,tree?14:62,cover);
        if(state.lessMotion){angle=room==1?-9:0;pitch=room>=0?38:Stage.Tilt;}
        // Look over the street trees at Nani's front door.
        if(room<0)
        {
            float approach=Weight(SupperView.Doorstep,165,434);
            pitch=Mathf.Lerp(pitch,42,approach);
            width=Mathf.Lerp(width,975,approach);
        }
        pitch=Mathf.Lerp(pitch,42,farm);
        angle=Mathf.Lerp(angle,-3,farm);
        if(room<0 && raceView>0 && !state.lessMotion)
        {
            float framing=Mathf.SmoothStep(0,1,raceView);
            width=Mathf.Lerp(width,1390,framing);
            bias=Vector2.Lerp(bias,new Vector2(836,1605)-p,framing);
            rise=Mathf.Lerp(rise,.12f,framing);
            pitch=Mathf.Lerp(pitch,41,framing);
            angle=Mathf.Lerp(angle,-6,framing);
        }
        float floorY=room==1 ? Visitor.root.position.y-6:0;
        if(snap || state.lessMotion)
        {
            headingAngle=angle; tilt=pitch; level=floorY;
            headingRate=tiltRate=levelRate=0;
        }
        else if(Free)
        {
            headingAngle=Mathf.SmoothDamp(headingAngle,angle,ref headingRate,.38f,58,dt);
            tilt=Mathf.SmoothDamp(tilt,pitch,ref tiltRate,.35f,77,dt);
            level=Mathf.SmoothDamp(level,floorY,ref levelRate,.12f,400,dt);
        }
        peek=snap?cover:Mathf.MoveTowards(peek,cover,dt*4);
        var flat=Quaternion.Euler(0,headingAngle,0)*Vector3.forward;
        var target=p+bias+new Vector2(flat.x,-flat.z)*width*Stage.H/Stage.W*rise/Mathf.Sin(tilt*Mathf.Deg2Rad);
        if(snap || state.lessMotion)
        {
            focus=target; span=width;
            spanRate=0; focusRate=Vector2.zero;
        }
        else if(Free)
        {
            focus=Vector2.SmoothDamp(focus,target,ref focusRate,.16f,Mathf.Infinity,dt);
            span=Mathf.SmoothDamp(span,width,ref spanRate,.30f,Mathf.Infinity,dt);
        }
        float t=TravelAmount;
        // At map scale the ortho ground projects onto the painted grid. The
        // cloud layer covers the hand-off, so the far side need not render.
        view.cullingMask=t>.54f?0:-1;
        float scale=span/Stage.W;
        float zoom=Mathf.Pow(5.6f/scale,t);
        view.orthographicSize=Screen.height/(2*Scale)*scale*zoom;
        var rotation=Quaternion.Euler(Mathf.Lerp(tilt,32.24f,t),headingAngle*(1-t),0);
        view.transform.rotation=rotation;
        Vector3 anchor=VisitorAnchor;
        // Keep the character models' asymmetrical faces on their authored side.
        foreach(var f in friends)f.root.rotation=Quaternion.Euler(0,headingAngle,0);
        guest.root.rotation=Quaternion.Euler(0,headingAngle,0);
        // Compute the old on-screen position before the tilt. Move that point
        // towards its portrait, rather than spinning around the town origin.
        Vector3 old=Quaternion.Inverse(Quaternion.Euler(tilt,headingAngle,0))*(anchor-Town.XYZ(focus,level));
        Vector2 origin=CanvasCentre+new Vector2(old.x,-old.y)/scale;
        Vector2 offset=(Vector2.Lerp(origin,MapPosition,t)-CanvasCentre)*scale*zoom;
        view.transform.position=anchor+rotation*new Vector3(-offset.x,offset.y,-3750);
    }
}
