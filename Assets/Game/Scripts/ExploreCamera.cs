using UnityEngine;

// One reversible, player-anchored trip between the neighbourhood and its map.
// The camera stays on the modelled side of the characters throughout.
public partial class AfterTheRain
{
    Vector2 focus, focusRate;
    float span, spanRate;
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
        float woods=Weight(new(-793,966),499,960);
        width=Mathf.Lerp(width,1230,woods);
        float yard=Weight(Town.Workshop,165,467);
        width=Mathf.Lerp(width,650,yard);
        bias+=(Town.Workshop-p)*.58f*yard;
        float tea=Weight(Town.Table,185,525);
        width=Mathf.Lerp(width,885,tea);
        bias+=(Town.Table-p)*.58f*tea;
        int room=Town.Inside(p);
        if(room>=0)
        {
            width=751;
            bias=(Town.Homes[room].center-p)*.54f;
        }
        float rise=Mathf.Lerp(.14f,.291f,lane);
        rise=Mathf.Lerp(rise,.228f+.075f*Mathf.InverseLerp(921,1216,p.y),woods);
        rise=Mathf.Lerp(rise,.245f,yard);
        rise=Mathf.Lerp(rise,.245f,tea);
        if(room>=0)rise=.061f;
        Vector2 target=p+bias-new Vector2(0,width*Stage.H/Stage.W*rise/Town.Sin);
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
        float scale=span/Stage.W;
        float zoom=Mathf.Pow(2.45f,t);
        view.orthographicSize=Screen.height/(2*Scale)*scale*zoom;
        var angle=Quaternion.Euler(Stage.Tilt+16*t,0,0);
        view.transform.rotation=angle;
        Vector3 anchor=Town.Ground(p)+Vector3.up*36;
        // Compute the old on-screen position before the tilt. Move that point
        // towards its portrait, rather than spinning around the town origin.
        Vector3 old=Quaternion.Inverse(Stage.Angle)*(anchor-Town.XYZ(focus));
        Vector2 origin=CanvasCentre+new Vector2(old.x,-old.y)/scale;
        Vector2 offset=(Vector2.Lerp(origin,MapPosition,t)-CanvasCentre)*scale*zoom;
        view.transform.position=anchor+angle*new Vector3(-offset.x,offset.y,-3750);
    }
}
