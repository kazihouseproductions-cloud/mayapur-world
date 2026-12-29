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
    public string lilies=""; // Last complete three-flower trick, in tap order.
    public Vector2 feet;
    public bool positioned, upstairs;
    public int townPlan;
    public SupperState supper=new();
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
                && (!o.brought || o.servedPaint>=0 && o.servedPattern>=0) && (!o.guest || o.brought && o.seated))
            {
                // The first town saves predate the garden. Keep their whole outing.
                if(o.supper==null || !o.supper.CompleteSave)o.supper=new SupperState();
                // In the original save a lit stove held exactly one serving.
                if(o.supper.servings?.Length!=4)o.supper.servings=new int[4];
                if(!LilyGame.Valid(o.lilies))o.lilies="";
                return o;
            }
        }
        catch(ArgumentException) { Debug.LogWarning("Unreadable outing. Opening the lane."); }
        return new Outing();
    }
    static bool Valid(int n) => n>=-1 && n<3;
}
