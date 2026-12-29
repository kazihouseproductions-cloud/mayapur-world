using System;
using UnityEngine;

// Everything transferred between the garden, the backpack, the stove and
// Nani's table is saved in the same JSON record as the rest of the outing.
[Serializable]
public sealed class SupperState
{
    public const int Capacity=6, Guests=4, Plots=12;
    public const float GrowTime=4, CookTime=3, RefillTime=8;
    public enum Item { Seed, Water, Vegetable, Fruit, Meal }
    public enum Crop { Empty, Sown, Growing, Ripe }
    public enum Heat { Off, Cooking, Ready }
    public int served=-1;  // Chiku's invitation changes this to zero.
    public int[] bag=new int[5];
    public int[] stock={6,6,3,3};  // crate, well, trees
    public float[] refill=new float[4];
    public Crop[] beds=new Crop[Plots];
    public float[] growing=new float[Plots];
    public Heat[] pans=new Heat[4];  // one independent pot per house
    public float[] cooking=new float[4];

    public bool Invited => served>=0;
    public bool Together => served==Guests;
    public int Count(Item item)=>bag[(int)item];
    public int InKitchen
    {
        get
        {
            int count=0;
            foreach(var pan in pans)if(pan!=Heat.Off)count++;
            return count;
        }
    }
    public bool CompleteSave => served>=-1 && served<=Guests &&
        bag?.Length==5 && stock?.Length==4 && refill?.Length==4 &&
        beds?.Length==Plots && growing?.Length==Plots && pans?.Length==4 && cooking?.Length==4;

    public string Invite()
    {
        if(Together) return "The four of us had supper at Nani’s!";
        if(Invited) return "One fruit and one vegetable make a meal.";
        served=0;
        return "Let’s cook four meals for Nani’s table!";
    }

    public bool Pick(int source,out string tip)
    {
        var item=source==0?Item.Seed:source==1?Item.Water:Item.Fruit;
        if(stock[source]<=0) { tip="More in "+Mathf.CeilToInt(refill[source])+" seconds."; return false; }
        if(Count(item)>=Capacity) { tip="Already carrying six. Use some first."; return false; }
        if(--stock[source]==0) refill[source]=RefillTime;
        bag[(int)item]++;
        tip=item==Item.Seed?"Tap a patch of soil to plant.":item==Item.Water?
            "Tap a planted seed to water it.":"A fruit! Cook it with a vegetable.";
        return true;
    }

    public bool Tend(int slot,out string tip)
    {
        switch(beds[slot])
        {
            case Crop.Empty:
                if(Count(Item.Seed)==0) { tip="Tap the wooden crate to get seeds."; return false; }
                bag[(int)Item.Seed]--;
                beds[slot]=Crop.Sown;
                tip="Bring water from the well.";
                return true;
            case Crop.Sown:
                if(Count(Item.Water)==0) { tip="Tap the well to collect water."; return false; }
                bag[(int)Item.Water]--;
                beds[slot]=Crop.Growing;
                growing[slot]=GrowTime;
                tip="Look for an orange carrot in four seconds.";
                return true;
            case Crop.Growing:
                tip="Still growing. Try another patch!";
                return false;
            default:
                if(Count(Item.Vegetable)>=Capacity) { tip="Six vegetables packed. The carrot can wait."; return false; }
                bag[(int)Item.Vegetable]++;
                beds[slot]=Crop.Empty;
                tip="Pick fruit from a tree to go with it.";
                return true;
        }
    }

    public bool Cook(int room,out string tip)
    {
        switch(pans[room])
        {
            case Heat.Off:
                if(Count(Item.Fruit)==0 || Count(Item.Vegetable)==0)
                { tip="Bring one fruit and one vegetable from the farm."; return false; }
                if(Count(Item.Meal)>=Capacity) { tip="Six meals packed. Serve one first."; return false; }
                bag[(int)Item.Fruit]--;
                bag[(int)Item.Vegetable]--;
                pans[room]=Heat.Cooking;
                cooking[room]=CookTime;
                tip="Cooking! Tap again when the lid comes off.";
                return true;
            case Heat.Cooking:
                tip="Almost ready. Wait for the lid to lift.";
                return false;
            default:
                if(Count(Item.Meal)>=Capacity) { tip="Backpack full. Your meal stays warm here."; return false; }
                bag[(int)Item.Meal]++;
                pans[room]=Heat.Off;
                tip=Invited?"Meal packed! Tap Nani’s table to serve.":"Meal packed! Meet Chiku at the farm.";
                return true;
        }
    }

    public bool Serve(out string tip)
    {
        if(!Invited) { tip="Meet Chiku at the farm for an invitation."; return false; }
        if(Together) { tip="Everyone has a place at the table!"; return false; }
        if(Count(Item.Meal)==0) { tip="Take a cooked meal from the stove first."; return false; }
        bag[(int)Item.Meal]--;
        served++;
        tip=Together?"Chiku, Nani and both friends are here!":served+" of 4 served. A place for everyone!";
        return true;
    }

    // Timers only advance during play. Return true on a visible transition.
    public bool Tick(float dt)
    {
        bool change=false;
        for(int i=0;i<beds.Length;i++)
            if(beds[i]==Crop.Growing && (growing[i]-=dt)<=0)
            { beds[i]=Crop.Ripe; change=true; }
        for(int i=0;i<stock.Length;i++)
            if(stock[i]==0 && (refill[i]-=dt)<=0)
            { stock[i]=i<2?6:3; change=true; }
        for(int i=0;i<pans.Length;i++)
            if(pans[i]==Heat.Cooking && (cooking[i]-=dt)<=0)
            { pans[i]=Heat.Ready; change=true; }
        return change;
    }
}
