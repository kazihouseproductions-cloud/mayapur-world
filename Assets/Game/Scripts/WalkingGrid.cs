using System;
using System.Collections.Generic;
using UnityEngine;

// Direct movement and tap-to-walk use the same continuous collision tests.
// The coarse grid is used only to find corners when a straight line is blocked.
public sealed class WalkingGrid
{
    readonly int Width, Count, Step;
    readonly Vector2 Origin;
    readonly Func<Vector2,bool> open,clearance;
    readonly bool[] floor;
    readonly int[] previous, queue;
    readonly List<Vector2> path=new();
    Vector2 Point(int index)=>Origin+new Vector2(index%Width,index/Width)*Step;
    public WalkingGrid(Func<Vector2,bool> isOpen,Vector2 origin,int width,int depth,int step,Func<Vector2,bool> padded=null)
    {
        Origin=origin;Width=width;Step=step;Count=width*depth;
        floor=new bool[Count]; previous=new int[Count]; queue=new int[Count];
        open=isOpen;
        clearance=padded??open;
        for(int i=0;i<Count;i++) floor[i]=clearance(Point(i));
    }
    bool Clear(Vector2 a, Vector2 b)
    {
        // Inflate the scenery by just over half a sample. This keeps a path
        // grazing a corner valid at different frame rates and walk speeds.
        int n=Mathf.CeilToInt(Vector2.Distance(a,b)/4);
        for(int i=1;i<n;i++)
        {
            var p=Vector2.Lerp(a,b,(float)i/n);
            if(!clearance(p) && (!(i==1 || i==n-1) || !open(p)))return false;
        }
        if(!open(b))return false;
        return true;
    }
    public Vector2 Slide(Vector2 from,Vector2 delta)
    {
        int steps=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/6));
        delta/=steps;
        for(int j=0;j<steps;j++)
        {
            if(open(from+delta)) from+=delta;
            else if(delta.x!=0 && open(from+new Vector2(delta.x,0))) from.x+=delta.x;
            else if(delta.y!=0 && open(from+new Vector2(0,delta.y))) from.y+=delta.y;
            else
            {
                // Slide along the sloped bridge rail or a diagonal facade.
                Vector2 tangent=new(-delta.y,delta.x);
                for(float bias=.25f;bias<=1;bias+=.25f)
                {
                    var a=from+(delta+tangent*bias)*.68f;
                    var b=from+(delta-tangent*bias)*.68f;
                    if(open(a)){from=a;break;}
                    if(open(b)){from=b;break;}
                }
            }
        }
        return from;
    }
    int Closest(Vector2 p,bool requireLink=false)
    {
        int best=-1;
        float distance=float.PositiveInfinity;
        int m=Mathf.RoundToInt((p.y-Origin.y)/Step);
        for(int i=requireLink?Mathf.Max(0,(m-3)*Width):0;i<(requireLink?Mathf.Min(Count,(m+4)*Width):Count);i++)
        {
            if(!floor[i])continue;
            float d=(Point(i)-p).sqrMagnitude;
            if(d<distance && (!requireLink || d<Step*Step*5 && Clear(p,Point(i)))) {best=i;distance=d;}
        }
        return best;
    }
    public Vector2 Snap(Vector2 p)=>open(p)?p:Point(Closest(p));

    public bool Route(Vector2 from,Vector2 to,Queue<Vector2> output)
    {
        output.Clear();
        to=Snap(to);
        if(Clear(from,to)){output.Enqueue(to);return true;}
        int start=Closest(from,true),end=Closest(to,true);
        if(start<0 || end<0)return false;
        Array.Fill(previous,-1);
        previous[start]=start;
        queue[0]=start;
        int next=0,last=1;
        while(next<last && previous[end]<0)
        {
            int current=queue[next++];
            for(int y=-1;y<=1;y++) for(int x=-1;x<=1;x++)
            {
                int j=current+y*Width+x;
                if(j<0 || j>=Count || previous[j]>=0 || !floor[j] || Mathf.Abs(current%Width-j%Width)>1) continue;
                if(x*y!=0 && (!floor[current+x] || !floor[current+y*Width]))continue;
                // A thin rotated wall can cut the segment even when both cells are free.
                // Verify the edge before visiting a cell so BFS can try a different parent.
                if(!Clear(Point(current),Point(j)))continue;
                previous[j]=current;queue[last++]=j;
            }
        }
        if(previous[end]<0)return false;
        path.Clear();path.Add(to);
        for(int i=end;i!=start;i=previous[i])path.Add(Point(i));
        path.Add(Point(start));
        for(int j=path.Count-1;j>=0;j--)
        {
            if(j>0 && Clear(from,path[j-1]))continue;
            if(!Clear(from,path[j])){output.Clear();return false;}
            output.Enqueue(path[j]);from=path[j];
        }
        return true;
    }
}
