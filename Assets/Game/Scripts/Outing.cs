using System;
using UnityEngine;

public enum Place { Lane, Forest, Yard, Garden }
public enum ViewMode { Play, Map, Clouds }

// Story memory is local. Making a new pot never removes the one already given away.
[Serializable]
public sealed class Outing
{
    public int version = 1;
    public Place place;
    public int pattern = -1, paint = -1, servedPattern = -1, servedPaint = -1;
    public bool printed, brought, seated, guest, quiet, lessMotion;
    public int boatsSailed;
    public Vector2 feet;
    public bool positioned;
    public static readonly string[] Patterns = {"leaf","flower","firefly"};
    public static readonly string[] Paints = {"gold","blue","coral"};
    public string Motif => pattern < 0 ? "" : Patterns[pattern];
    public bool HasGift => printed && (!brought || paint != servedPaint || pattern != servedPattern);

    public Place Next => HasGift || brought && !guest ? Place.Garden :
        pattern < 0 ? Place.Forest : !printed ? Place.Yard : Place.Lane;

    public void Discover(int choice)
    {
        if(pattern!=choice) printed=false;
        pattern=choice;
    }

    public void Paint(int choice)
    {
        if(paint!=choice) printed=false;
        paint=choice;
    }

    public bool Print()
    {
        if(pattern<0 || paint<0) return false;
        return printed=true;
    }

    public bool Give()
    {
        if(!HasGift) return false;
        servedPattern=pattern;
        servedPaint=paint;
        brought=true;
        return true;
    }

    public static Outing Load(string key)
    {
        try {
            var o=JsonUtility.FromJson<Outing>(PlayerPrefs.GetString(key,""));
            if(o!=null && o.version==1 && (uint)o.place<4 && Valid(o.pattern) && Valid(o.paint) &&
                Valid(o.servedPaint) && Valid(o.servedPattern) && (!o.printed || o.paint>=0 && o.pattern>=0)
                && (!o.brought || o.servedPaint>=0 && o.servedPattern>=0) && (!o.guest || o.brought && o.seated)) return o;
        }
        catch(ArgumentException) { Debug.LogWarning("Unreadable outing. Opening the lane."); }
        return new Outing();
    }
    static bool Valid(int n) => n>=-1 && n<3;
}

// Paths match the banks and furniture on the four illustrations. Clamp at every
// step so dragging and tapping follow identical walkable ground.
public static class Paths
{
    public static readonly Vector2[] Pins = {new(1008,208), new(190,201), new(333,610), new(510,354)};
    public static readonly Vector2[] Starts = {new(1046,860),new(731,704),new(1058,773),new(533,738)};
    public static readonly Vector2[] Marks = {new(1115,127), new(300,346), new(855,279)};
    public static readonly string[] Names = {"After the Rain","Mayabon","Baagh's yard","Kumira's garden"};
    public static Vector2 Ground(Place place, Vector2 p)
    {
        float x=p.x, y=p.y;
        switch(place)
        {
            case Place.Lane:
                x=Mathf.Clamp(x,314,1338);
                float bank=RainProps.WaterY(x);
                y=Mathf.Clamp(y,bank-95,bank+(x<782 ? 30:68));
                break;
            case Place.Forest:
                y=Mathf.Clamp(y,422,908);
                float t=Mathf.InverseLerp(798,480,y);
                float center=Mathf.Lerp(646,864,t);
                float width=Mathf.Lerp(104,72,t)+Mathf.Max(0,y-790)*.57f+Mathf.Max(0,485-y)*8.1f;
                x=Mathf.Clamp(x,center-width,center+width);
                break;
            case Place.Yard:
                x=Mathf.Clamp(x,300,1370);
                float edge=Mathf.InverseLerp(273,156,Mathf.Abs(x-819));
                y=Mathf.Clamp(y,Mathf.Lerp(686,872,edge),895);
                if(x<637 && x>411) y=Mathf.Max(y,815);
                break;
            default:
                x=Mathf.Clamp(x,307,1378);
                float front=Mathf.InverseLerp(326,213,Mathf.Abs(x-840));
                y=Mathf.Clamp(y,Mathf.Lerp(602,863,front),898);
                break;
        }
        return new(x,y);
    }

    public static Vector2 Walk(Place place,Vector2 from,Vector2 to,float step)
    {
        to=Ground(place,to);
        // Follow the bend in the bamboo bridge first, then walk across the bank.
        if(place==Place.Forest && from.y>486 && to.y<485)
            to=Vector2.Lerp(new(862,477),to,Mathf.InverseLerp(525,486,from.y));
        if(place==Place.Forest && from.y<485 && to.y>485 && Mathf.Abs(from.x-856)>80)
            to=new(856,452);
        return Ground(place,Vector2.MoveTowards(from,to,step));
    }
}