using System;
using System.Collections.Generic;

namespace AshenVigil.Core
{
    public class Enemy : Body
    {
        public string id,type;
        public float home,health,maxHealth,cooldown=1,stun,deathTime;
        public int serial;
        public bool dead;
        public EnemyAttack attack;
        public ClothNode[] corpse;
    }
    public class EnemyAttack
    {
        public string id;
        public Move move;
        public float time,targetX,targetY;
        public int facing;
        public bool hit,released;
    }
    public class Arrow { public string id; public float x,y,vx,vy,life=3,damage; }
    public struct Strike { public float x,y,ex,ey,pad; }
    public sealed class CombatSystem
    {
        readonly GameSimulation game;
        public readonly List<Enemy> Enemies=new List<Enemy>();
        public readonly List<Arrow> Arrows=new List<Arrow>();
        public CombatSystem(GameSimulation game){this.game=game;Reset();}
        public void Reset()
        {
            Enemies.Clear();Arrows.Clear();
            foreach(var e in game.World.encounters)
            {
                float top=e.floor,best=float.MaxValue;
                foreach(var s in game.World.platforms)if(e.x+14>=s.x&&e.x+14<=s.x+s.w)
                {float h=s.Height(e.x+14),d=Math.Abs(h-e.floor);if(d<best){best=d;top=h;}}
                float health=e.type=="axe"?110:e.type=="bow"?65:80;
                Enemies.Add(new Enemy{id=e.id,type=e.type,x=e.x,y=top-62,w=28,h=62,home=e.x,facing=-1,health=health,maxHealth=health});
            }
        }
        public bool Sanctuary(Body p)
        {
            if(p.x<2350)return true;
            foreach(var o in game.World.objects)if(o.type=="flame"&&Math.Abs(o.x-p.Center)<175&&Math.Abs(o.y-p.Feet)<100)return true;
            return false;
        }
        public string Receive(string id,int damage,int direction)
        {
            var p=game.Player;
            if(p.weave>0&&p.weaveAttack==id)return "evaded";
            if(p.invulnerable>0)return "blocked";
            var a=p.action;
            if(a!=null&&a.kind=="dodge"&&!a.perfectUsed&&a.time>=.015f&&a.time<=.115f)
            {a.perfectUsed=true;p.weave=.12f;p.weaveAttack=id;game.Emit("perfect-dodge","Perfect dodge · slipped through the attack");return "evaded";}
            game.Damage((int)Math.Round(damage*(string.IsNullOrEmpty(game.State.equipped.armor)?1:.85f)));
            if(game.Player==p){p.knockback=direction*150;p.vy=Math.Min(p.vy,-95);p.grounded=false;}
            return "hit";
        }
        public static Strike? Blade(Body p)
        {
            var a=p.action;if(a==null||a.kind!="swing"||a.time<.17f||a.time>=.30f)return null;
            float t=(a.time-.17f)/.13f,angle=a.combo==1?1.2f-t*2.9f:-1.7f+t*2.9f;
            return new Strike{x=p.Center,y=p.y+23,ex=p.Center+Maths.Cos(angle)*58*a.facing,ey=p.y+23+Maths.Sin(angle)*58,pad=5};
        }
        public static Strike? EnemyStrike(Enemy z)
        {
            var a=z.attack;if(a==null||a.move.id=="shot"||a.time<a.move.windup||a.time>=a.move.windup+a.move.active)return null;
            float t=(a.time-a.move.windup)/a.move.active;
            float angle=a.move.id=="cleave"?-1.6f+t*2.5f:a.move.id=="sweep"?-.6f+t*1.2f:0;
            float reach=a.move.reach*((a.move.id=="jab"||a.move.id=="shove")?.6f+.4f*Maths.Sin(t*(float)Math.PI):1);
            return new Strike{x=z.Center,y=z.y+23,ex=z.Center+Maths.Cos(angle)*reach*a.facing,ey=z.y+23+Maths.Sin(angle)*reach,pad=a.move.id=="cleave"?10:7};
        }
        void StartAttack(Enemy z,string id)
        {
            z.attack=new EnemyAttack{id=z.id+":"+(++z.serial),move=Array.Find(game.World.moves,m=>m.id==id),facing=z.facing,targetX=game.Player.Center,targetY=game.Player.y+24};
        }
        void Hurt(Enemy z,int damage,int facing)
        {
            z.health=Math.Max(0,z.health-damage);z.stun=.3f;z.vx=facing*170;z.vy=-100;z.grounded=false;z.attack=null;game.Emit("enemy-hit");
            if(z.health>0)return;
            z.dead=true;
            Point[] offsets={new Point(0,9),new Point(0,26),new Point(0,43),new Point(-17,36),new Point(21,34),new Point(-9,61),new Point(11,61)};
            z.corpse=new ClothNode[7];for(int i=0;i<7;i++)
            {var v=offsets[i];z.corpse[i]=new ClothNode(z.Center+v.x,z.y+v.y);z.corpse[i].px-=facing*(1.2f+i*.1f);z.corpse[i].py++;}
            game.Emit("enemy-killed");
        }
        public void Update(float dt)
        {
            var p=game.Player;p.weave=Math.Max(0,p.weave-dt);bool safe=Sanctuary(p);var blade=Blade(p);
            if(blade.HasValue)foreach(var z in Enemies)
                if(!z.dead&&!p.action.hits.Contains(z.id)&&Hits(blade.Value,z)&&!Wall(blade.Value.x,blade.Value.y,z.Center,z.y+24))
                {p.action.hits.Add(z.id);Hurt(z,(game.State.equipped.sword=="pilgrim-sword"?48:34)+(p.action.combo==1?10:0),p.action.facing);}
            foreach(var z in Enemies)
            {
                if(Math.Abs(z.x-p.x)>1400)continue;
                if(z.dead){Corpse(z,dt);continue;}
                z.stun=Math.Max(0,z.stun-dt);z.cooldown=Math.Max(0,z.cooldown-dt);
                float dx=p.Center-z.Center,dy=p.Feet-z.Feet;
                bool visible=!safe&&Math.Abs(dx)<(z.type=="bow"?640:450)&&Math.Abs(dy)<110&&Math.Abs(p.x-z.home)<650&&!Wall(z.Center,z.y+20,p.Center,p.y+25);
                if(safe)z.attack=null;
                if(z.stun>0)z.vx*=(float)Math.Exp(-dt*4);
                else if(z.attack!=null)
                {
                    var a=z.attack;var m=a.move;a.time+=dt;
                    if(m.id=="shot"&&a.time<m.windup-.24f){a.targetX=p.Center;a.targetY=p.y+24;}
                    z.vx=a.time>=m.windup&&a.time<m.windup+m.active?m.lunge*a.facing:0;
                    if(m.id=="shot"&&!a.released&&a.time>=m.windup)
                    {
                        a.released=true;float x=z.Center+a.facing*25,y=z.y+22,flight=Math.Max(.12f,Math.Abs(a.targetX-x)/520);
                        if(Arrows.Count<24)Arrows.Add(new Arrow{id=a.id,x=x,y=y,vx=a.facing*520,vy=(a.targetY-y)/flight-240*flight,damage=m.damage});
                        game.Emit("arrow-shot");
                    }
                    if(a.time>=m.windup+m.active+m.recovery){z.attack=null;z.cooldown=.35f;}
                }
                else
                {
                    int dir=visible?Math.Sign(dx):Math.Sign(z.home-z.x);if(dir!=0)z.facing=dir;
                    float distance=Math.Abs(dx),desired=z.type=="bow"?290:48;
                    int move=visible&&distance>desired?dir:!visible&&Math.Abs(z.home-z.x)>20?dir:0;
                    if(visible&&z.type=="bow"&&distance<160)move=-dir;
                    float probe=z.Center+move*28;
                    if(move!=0&&!game.Solids.Exists(s=>probe>=s.x&&probe<=s.x+s.w&&Math.Abs(s.Height(probe)-z.Feet)<22))move=0;
                    z.vx+=Maths.Clamp(move*(z.type=="fist"?76:55)-z.vx,-600*dt,600*dt);
                    if(visible&&z.grounded&&z.cooldown<=0&&distance<(z.type=="bow"?610:88))
                        StartAttack(z,z.type=="bow"?(distance<85?"shove":"shot"):z.type=="axe"?(z.serial%2==1?"sweep":"cleave"):(z.serial%2==1?"lunge":"jab"));
                }
                float oldX=z.x,oldY=z.y;bool was=z.grounded;z.vy=Math.Min(1000,z.vy+1850*dt);game.Move(z,dt,oldX,oldY,was,false);
                z.phase+=Math.Abs(z.x-oldX)/76;
                if(z.y>game.World.height){z.dead=true;continue;}
                var strike=EnemyStrike(z);
                if(!safe&&strike.HasValue&&!z.attack.hit&&Hits(strike.Value,p)&&!Wall(strike.Value.x,strike.Value.y,p.Center,p.y+24))
                {z.attack.hit=true;Receive(z.attack.id,(int)z.attack.move.damage,z.attack.facing);if(p!=game.Player)return;}
            }
            for(int i=Arrows.Count-1;i>=0;i--)
            {
                var a=Arrows[i];float x=a.x,y=a.y;a.vy+=480*dt;a.x+=a.vx*dt;a.y+=a.vy*dt;a.life-=dt;
                float? wall=TerrainHit(x,y,a.x,a.y),hit=BoxFraction(x,y,a.x,a.y,p.x-3,p.y-3,p.w+6,p.h+6);
                if(a.life<=0||(wall.HasValue&&(!hit.HasValue||wall.Value<=hit.Value))){Arrows.RemoveAt(i);continue;}
                if(hit.HasValue)
                {Arrows.RemoveAt(i);if(!safe)Receive(a.id,(int)a.damage,Math.Sign(a.vx));if(game.Player!=p)return;}
            }
        }
        static readonly int[,] Links={{0,1,17},{1,2,17},{1,3,21},{1,4,24},{2,5,21},{2,6,21},{3,4,35},{5,6,19}};
        void Corpse(Enemy z,float dt)
        {
            z.deathTime+=dt;if(z.corpse==null||z.deathTime>4)return;
            foreach(var n in z.corpse)n.Integrate(dt,0,1100,.98f);
            for(int pass=0;pass<6;pass++)
            {
                for(int j=0;j<Links.GetLength(0);j++)ClothNode.Constrain(z.corpse[Links[j,0]],z.corpse[Links[j,1]],Links[j,2],false);
                foreach(var n in z.corpse)n.Ground(game.Solids,2,15);
            }
        }
        public static bool Hits(Strike s,Body b){return BoxFraction(s.x,s.y,s.ex,s.ey,b.x-s.pad,b.y-s.pad,b.w+s.pad*2,b.h+s.pad*2).HasValue;}
        public static float? BoxFraction(float ax,float ay,float bx,float by,float x,float y,float w,float h)
        {
            float lo=0,hi=1;
            if(!Slab(ax,bx-ax,x,x+w,ref lo,ref hi)||!Slab(ay,by-ay,y,y+h,ref lo,ref hi))return null;
            return lo;
        }
        static bool Slab(float start,float d,float min,float max,ref float lo,ref float hi)
        {
            if(Math.Abs(d)<.0000001f)return start>=min&&start<=max;
            float a=(min-start)/d,b=(max-start)/d;if(a>b){float swap=a;a=b;b=swap;}
            lo=Math.Max(lo,a);hi=Math.Min(hi,b);return lo<=hi;
        }
        public bool Wall(float ax,float ay,float bx,float by){return TerrainHit(ax,ay,bx,by).HasValue;}
        float? TerrainHit(float ax,float ay,float bx,float by)
        {
            float first=float.PositiveInfinity;
            foreach(var s in game.Solids)
            {
                if(s.surface==null||s.surface.Length==0)
                {var t=BoxFraction(ax,ay,bx,by,s.x,s.y,s.w,s.h);if(t.HasValue)first=Math.Min(first,t.Value);continue;}
                if(ax>=s.x&&ax<=s.x+s.w&&ay>=s.Height(ax)&&ay<=s.y+s.h)return 0;
                int n=s.surface.Length;
                for(int i=0;i<n+2;i++)
                {
                    Point c=PolygonPoint(s,i),e=PolygonPoint(s,(i+1)%(n+2));
                    float dx=bx-ax,dy=by-ay,ux=e.x-c.x,uy=e.y-c.y,den=dx*uy-dy*ux;
                    if(Math.Abs(den)<.0000001f)continue;
                    float t=((c.x-ax)*uy-(c.y-ay)*ux)/den,v=((c.x-ax)*dy-(c.y-ay)*dx)/den;
                    if(t>=0&&t<=1&&v>=0&&v<=1)first=Math.Min(first,t);
                }
            }
            return float.IsPositiveInfinity(first)?(float?)null:first;
        }
        static Point PolygonPoint(Surface s,int i)
        {return i<s.surface.Length?new Point(s.x+s.surface[i].x,s.y+s.surface[i].y):i==s.surface.Length?new Point(s.x+s.w,s.y+s.h):new Point(s.x,s.y+s.h);}
    }
}
