using System;
using System.Collections.Generic;

namespace AshenVigil.Core
{
    [Serializable] public struct Point
    {
        public float x, y;
        public Point(float x, float y) { this.x=x; this.y=y; }
    }
    [Serializable] public class Surface
    {
        public string id, kind, flag;
        public float x,y,w,h;
        public bool oneWay;
        public Point[] surface = new Point[0];
        public float Height(float worldX)
        {
            if(surface==null || surface.Length==0) return y;
            float local=Maths.Clamp(worldX-x,0,w);
            for(int i=1;i<surface.Length;i++)
                if(local<=surface[i].x) return y+surface[i-1].y+(surface[i].y-surface[i-1].y)*(local-surface[i-1].x)/(surface[i].x-surface[i-1].x);
            return y+surface[surface.Length-1].y;
        }
        public float Slope(float worldX)
        {
            if(surface==null) return 0;
            float local=Maths.Clamp(worldX-x,0,w);
            for(int i=1;i<surface.Length;i++) if(local<=surface[i].x)
                return (surface[i].y-surface[i-1].y)/(surface[i].x-surface[i-1].x);
            return 0;
        }
    }
    [Serializable] public class WorldObject
    {
        public string id,type,name,title,text,item,terrainId;
        public float x,y,w,h;
        public int count=1;
    }
    [Serializable] public class Region
    {
        public string id,name,numeral,tone,description;
        public float x,end,maxY=100000;
    }
    [Serializable] public class Ladder { public string id,flag,item; public float x,top,bottom; }
    [Serializable] public class Item { public string id,name,type,slot,description; }
    [Serializable] public class Encounter { public string id,type; public float x,floor; }
    [Serializable] public class Move { public string id; public float windup,active,recovery,reach,damage,lunge; }
    [Serializable] public class WorldData
    {
        public float width,height;
        public int version;
        public Point spawn;
        public Region[] regions;
        public Surface[] platforms,gates;
        public WorldObject[] objects;
        public Ladder[] ladders;
        public Item[] items;
        public Encounter[] encounters;
        public Move[] moves;
        public Region RegionAt(float x,float y)
        {
            foreach(var r in regions) if(r.id=="bellkeeper" && x>=r.x && x<r.end && y<r.maxY)return r;
            foreach(var r in regions) if(r.id!="bellkeeper" && x>=r.x && x<r.end)return r;
            return regions[0];
        }
    }
    [Serializable] public class Equipment { public string sword,armor; }
    [Serializable] public class SaveData
    {
        public int version=1,health=100,heals,deaths,will;
        public string checkpoint;
        public Equipment equipped=new Equipment();
        public List<string> inventory=new List<string>(),opened=new List<string>(),flags=new List<string>(),visited=new List<string>();
        public float elapsed;
        public bool finished;
    }
    public struct Controls
    {
        public bool left,right,up,down,sprint,jump,jumpRelease,dash,attack,interact,heal,special,skip;
        public void ClearEdges(){jump=jumpRelease=dash=attack=interact=heal=special=skip=false;}
    }
    public class ActionState
    {
        public string kind,name;
        public float time,entryAngle=.45f;
        public int facing,combo,move,family;
        public bool queued,struck,restored,perfectUsed,launched,empowered;
        public HashSet<string> hits=new HashSet<string>();
    }
    public class Body
    {
        public float x,y,w=32,h=74,vx,vy,coyote,buffer,dash,dashCooldown,drop,actionCooldown,invulnerable,knockback,phase,lean,land;
        public int facing=1,jumps;
        public bool grounded=true,climbing,airDashed,specialReady;
        public ActionState action;
        public string weaveAttack;
        public float weave,stagger;
        public int hurtDirection;
        public float Feet {get{return y+h;}}
        public float Center {get{return x+w/2;}}
    }
    public class GameEvent
    {
        public string type,title,text;
        public GameEvent(string type,string text=null,string title=null){this.type=type;this.text=text;this.title=title;}
    }
    public static class Maths
    {
        public static float Clamp(float v,float a,float b){return Math.Max(a,Math.Min(b,v));}
        public static float Lerp(float a,float b,float t){return a+(b-a)*t;}
        public static float Distance(float x,float y){return (float)Math.Sqrt(x*x+y*y);}
        public static float Sin(float x){return (float)Math.Sin(x);}
        public static float Cos(float x){return (float)Math.Cos(x);}
        public const float Walkable=.577350269f;
    }
}
