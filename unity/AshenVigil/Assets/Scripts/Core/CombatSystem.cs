using System;
using System.Collections.Generic;

namespace AshenVigil.Core
{
    public class Enemy : Body
    {
        public string id,type;
        public float home,health,maxHealth,cooldown=1,stun,deathTime,memory,lastSeenX,lastSeenY,jumpCooldown;
        public int serial;
        public bool dead,running,willReleased,burning;
        public EnemyAttack attack;
        public ClothNode[] corpse;
    }
    public class EnemyAttack
    {
        public string id;
        public Move move;
        public float time,targetX,targetY;
        public int facing,combo;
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
                foreach(var s in game.World.platforms)if(e.x+18>=s.x&&e.x+18<=s.x+s.w)
                {float h=s.Height(e.x+18),d=Math.Abs(h-e.floor);if(d<best){best=d;top=h;}}
                float health=e.type=="axe"?155:e.type=="bow"?95:115;
                float height=e.type=="axe"?102:94;
                bool burning=e.id.StartsWith("furnace-");if(burning){health*=1.45f;height*=1.08f;}
                Enemies.Add(new Enemy{id=e.id,type=e.type,burning=burning,x=e.x,y=top-height,w=38,h=height,home=e.x,facing=-1,health=health,maxHealth=health});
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
            var p=game.Player;if(game.Dead||game.Story.Active)return "blocked";
            if(p.weave>0&&p.weaveAttack==id)return "evaded";
            if(p.invulnerable>0)return "blocked";
            var a=p.action;
            if(a!=null&&a.kind=="dodge"&&!a.perfectUsed&&a.time>=.015f&&a.time<=.115f)
            {a.perfectUsed=true;p.weave=.12f;p.weaveAttack=id;game.PerfectFocus();game.Emit("perfect-dodge");return "evaded";}
            game.Damage((int)Math.Round(damage*(game.State.equipped.armor=="cinder-armor"?.70f:string.IsNullOrEmpty(game.State.equipped.armor)?1:.85f)),direction);
            if(game.Player==p&&!game.Dead&&!game.Story.Active){p.vx=direction*145;p.knockback=direction*35;}
            return "hit";
        }
        public static Strike? Blade(Body p)
        {
            var a=p.action;if(!SwordMotion.Active(a))return null;
            float angle=SwordMotion.Angle(a),reach=SwordMotion.Get(a).reach;var origin=SwordMotion.Origin(p);
            return new Strike{x=origin.x,y=origin.y,ex=origin.x+Maths.Cos(angle)*reach*a.facing,ey=origin.y+Maths.Sin(angle)*reach,pad=7};
        }
        public static int PlayerDamage(GameSimulation game)
        {var a=game.Player.action;int normal=(int)((game.State.equipped.sword=="obsidian-sword"?78:game.State.equipped.sword=="rift-sword"?62:game.State.equipped.sword=="pilgrim-sword"?48:34)*SwordMotion.Get(a).damage);return normal*(a.empowered?4:1);}
        public static Strike? EnemyStrike(Enemy z)
        {
            var a=z.attack;if(a==null||a.move.id=="shot"||a.time<a.move.windup||a.time>=a.move.windup+a.move.active)return null;
            float t=(a.time-a.move.windup)/a.move.active;
            float angle=a.move.id=="cleave"||a.move.id=="sweep"?EnemyWeaponAngle(z):0;
            float reach=a.move.reach*((a.move.id=="jab"||a.move.id=="shove")?.6f+.4f*Maths.Sin(t*(float)Math.PI):1);
            return new Strike{x=z.Center,y=z.Feet-z.h*.61f,ex=z.Center+Maths.Cos(angle)*reach*a.facing,ey=z.Feet-z.h*.61f+Maths.Sin(angle)*reach,pad=a.move.id=="cleave"?12:9};
        }
        public static float EnemyWeaponAngle(Enemy z)
        {
            var a=z.attack;if(a==null)return .6f;var m=a.move;float ready=m.id=="sweep"?-.6f:-1.6f,finish=m.id=="sweep"?.6f:.9f;
            if(a.time<m.windup)return Maths.Lerp(.6f,ready,SwordMotion.Ease(a.time/m.windup));
            if(a.time<m.windup+m.active)return Maths.Lerp(ready,finish,SwordMotion.Ease((a.time-m.windup)/m.active));
            return Maths.Lerp(finish,.6f,SwordMotion.Ease((a.time-m.windup-m.active)/m.recovery));
        }
        public static string SequenceMove(string type,int step)
        {return type=="axe"?(step==0?"cleave":"sweep"):type=="bow"?"shot":step==0?"jab":step==1?"backhand":"lunge";}
        public static int SequenceLength(string type){return type=="fist"?3:2;}
        void StartAttack(Enemy z,string id,int combo=0)
        {
            z.attack=new EnemyAttack{id=z.id+":"+(++z.serial),move=Array.Find(game.World.moves,m=>m.id==id),combo=combo,facing=z.facing,targetX=game.Player.Center,targetY=game.Player.y+32};
            if(z.burning){var m=z.attack.move;z.attack.move=new Move{id=m.id,windup=m.windup,active=m.active,recovery=m.recovery,reach=m.reach*1.08f,damage=m.damage*1.25f,lunge=m.lunge*1.12f};}
            z.running=false;
        }
        void Hurt(Enemy z,int damage,int facing)
        {
            bool braced=z.type=="axe"&&z.attack!=null&&z.attack.time>z.attack.move.windup*.65f&&z.attack.time<z.attack.move.windup+z.attack.move.active;
            z.health=Math.Max(0,z.health-damage);game.Emit("enemy-hit");
            if(!braced||z.health<=0){z.stun=.24f;z.vx=facing*140;z.vy=-85;z.grounded=false;z.attack=null;}
            if(z.health>0)return;
            z.dead=true;
            Point[] offsets={new Point(0,9),new Point(0,26),new Point(0,43),new Point(-17,36),new Point(21,34),new Point(-9,61),new Point(11,61)};
            z.corpse=new ClothNode[7];for(int i=0;i<7;i++)
            {var v=offsets[i];z.corpse[i]=new ClothNode(z.Center+v.x,z.y+v.y*z.h/62);z.corpse[i].px-=facing*(1.2f+i*.1f);z.corpse[i].py++;}
            game.Emit("enemy-killed");
        }
        public void Update(float dt)
        {
            var p=game.Player;p.weave=Math.Max(0,p.weave-dt);bool safe=Sanctuary(p);var blade=Blade(p);
            if(game.Dead)return;
            if(blade.HasValue)foreach(var z in Enemies)
                if(!z.dead&&!p.action.hits.Contains(z.id)&&Hits(blade.Value,z)&&!Wall(blade.Value.x,blade.Value.y,z.Center,z.y+24))
                {p.action.hits.Add(z.id);Hurt(z,PlayerDamage(game),p.action.facing);}
            foreach(var z in Enemies)
            {
                if(z.dead){Corpse(z,dt);continue;}
                if(Math.Abs(z.x-p.x)>1400)continue;
                z.stun=Math.Max(0,z.stun-dt);z.cooldown=Math.Max(0,z.cooldown-dt);z.jumpCooldown=Math.Max(0,z.jumpCooldown-dt);z.running=false;
                float dx=p.Center-z.Center,dy=p.Feet-z.Feet;
                bool visible=!safe&&Math.Abs(dx)<900&&Math.Abs(dy)<260&&Math.Abs(p.x-z.home)<1300&&!Wall(z.Center,z.y+28,p.Center,p.y+32);
                if(visible){z.memory=2.2f;z.lastSeenX=p.Center+Maths.Clamp(p.vx*.12f,-65,65);z.lastSeenY=p.Feet;}
                else z.memory=Math.Max(0,z.memory-dt);
                if(safe){z.attack=null;z.memory=0;}
                if(z.stun>0)z.vx*=(float)Math.Exp(-dt*4);
                else if(z.attack!=null)
                {
                    var a=z.attack;var m=a.move;a.time+=dt;
                    // Track during preparation, then commit so a deliberate dodge can beat the attack.
                    if(visible&&a.time<m.windup-(z.type=="axe"?.38f:.20f))
                    {a.targetX=p.Center+Maths.Clamp(p.vx*.16f,-80,80);a.targetY=p.y+32;if(Math.Abs(dx)>12)a.facing=z.facing=Math.Sign(dx);}
                    float active=(a.time-m.windup)/m.active;
                    float desired=a.time>=m.windup&&active<1?m.lunge*a.facing*(float)Math.Sin(Math.PI*Maths.Clamp(active,0,1)):0;
                    z.vx+=Maths.Clamp(desired-z.vx,-1400*dt,1400*dt);
                    if(m.id=="shot"&&!a.released&&a.time>=m.windup)
                    {
                        a.released=true;float x=z.Center+a.facing*30,y=z.y+30,flight=Math.Max(.12f,Math.Abs(a.targetX-x)/590);
                        if(Arrows.Count<24)Arrows.Add(new Arrow{id=a.id,x=x,y=y,vx=a.facing*590,vy=(a.targetY-y)/flight-240*flight,damage=m.damage});
                        game.Emit("arrow-shot");
                    }
                    if(a.time>=m.windup+m.active+m.recovery)
                    {
                        bool follow=visible&&a.move.id!="shove"&&a.combo+1<SequenceLength(z.type)&&Math.Abs(dy)<100&&
                            Math.Abs(dx)<(z.type=="bow"?760:150)&&dx*a.facing>0;
                        if(follow)StartAttack(z,SequenceMove(z.type,a.combo+1),a.combo+1);
                        else{z.attack=null;z.cooldown=z.type=="axe"?1.15f:.70f;}
                    }
                }
                else
                {
                    bool chase=z.memory>0;float goal=chase?z.lastSeenX:z.home+z.w/2;
                    int dir=Math.Sign(goal-z.Center);if(dir!=0)z.facing=dir;
                    float distance=Math.Abs(dx),desired=z.type=="bow"?330:58;
                    int move=chase&&(distance>desired||Math.Abs(dy)>75)?dir:!chase&&Math.Abs(z.home-z.x)>20?dir:0;
                    if(visible&&z.type=="bow"&&distance<190)move=-dir;
                    float probe=z.Center+move*(z.w/2+22);
                    bool floor=game.Solids.Exists(s=>probe>=s.x&&probe<=s.x+s.w&&Math.Abs(s.Height(probe)-z.Feet)<22);
                    if(move!=0&&z.grounded&&(!floor||(chase&&dy< -50)))
                    {
                        if(!chase||!TryJump(z,move,p))move=0;
                    }
                    // Do not crowd another attacker or cross the boundary of a resting flame.
                    if(move!=0&&z.grounded)
                    {
                        var ahead=new Body{x=probe-z.w/2,y=z.y,w=z.w,h=z.h};
                        if(Sanctuary(ahead)&&chase)move=0;
                        foreach(var other in Enemies)if(other!=z&&!other.dead&&Math.Abs(other.Feet-z.Feet)<40&&
                            (other.Center-z.Center)*move>0&&Math.Abs(other.Center-z.Center)<40){move=0;break;}
                    }
                    z.running=chase&&move!=0&&(distance>145||!z.grounded);
                    float speed=z.running?(z.type=="fist"?190:z.type=="axe"?140:135):65;
                    if(z.grounded)z.vx+=Maths.Clamp(move*speed-z.vx,-950*dt,950*dt);
                    if(visible&&z.grounded&&z.cooldown<=0&&Math.Abs(dy)<95&&distance<(z.type=="bow"?760:110)&&CanAttack(z))
                        StartAttack(z,z.type=="bow"&&distance<85?"shove":SequenceMove(z.type,0));
                }
                float oldX=z.x,oldY=z.y;bool was=z.grounded;z.vy=Math.Min(1000,z.vy+1850*dt);game.Move(z,dt,oldX,oldY,was,false);
                z.phase+=Math.Abs(z.x-oldX)/(Math.Abs(z.vx)>150?120:65);
                if(z.y>game.World.height){z.dead=true;continue;}
                var strike=EnemyStrike(z);
                if(!safe&&strike.HasValue&&!z.attack.hit&&Hits(strike.Value,p)&&!Wall(strike.Value.x,strike.Value.y,p.Center,p.y+24))
                {z.attack.hit=true;Receive(z.attack.id,(int)z.attack.move.damage,z.attack.facing);if(p!=game.Player||game.Dead)return;}
            }
            for(int i=Arrows.Count-1;i>=0;i--)
            {
                var a=Arrows[i];float x=a.x,y=a.y;a.vy+=480*dt;a.x+=a.vx*dt;a.y+=a.vy*dt;a.life-=dt;
                float height=HurtHeight(p);
                float? wall=TerrainHit(x,y,a.x,a.y),hit=BoxFraction(x,y,a.x,a.y,p.x-3,p.Feet-height-3,p.w+6,height+6);
                if(a.life<=0||(wall.HasValue&&(!hit.HasValue||wall.Value<=hit.Value))){Arrows.RemoveAt(i);continue;}
                if(hit.HasValue)
                {Arrows.RemoveAt(i);if(!safe)Receive(a.id,(int)a.damage,Math.Sign(a.vx));if(game.Player!=p||game.Dead)return;}
            }
        }
        bool CanAttack(Enemy self)
        {
            int close=0,archers=0;
            foreach(var other in Enemies)if(other!=self&&!other.dead&&other.attack!=null&&Math.Abs(other.x-game.Player.x)<850)
            {if(other.type=="bow")archers++;else close++;}
            return self.type=="bow"?archers<1:close<2;
        }
        bool TryJump(Enemy z,int dir,Body player)
        {
            if(z.jumpCooldown>0)return false;
            Surface landing=null;float score=float.MaxValue;
            foreach(var s in game.Solids)
            {
                float x=dir>0?Math.Max(z.Center+65,s.x+z.w):Math.Min(z.Center-65,s.x+s.w-z.w);
                if(x<s.x||x>s.x+s.w||Math.Abs(x-z.Center)>230)continue;
                float y=s.Height(x),rise=z.Feet-y;
                if(rise>140||rise< -110||Math.Abs(s.Slope(x))>Maths.Walkable)continue;
                if(rise<24&&Math.Abs(x-z.Center)<90)continue;
                float cost=Math.Abs(player.Center-x)+Math.Abs(player.Feet-y)*2;
                if(cost>=Math.Abs(player.Center-z.Center)+Math.Abs(player.Feet-z.Feet)*2-20)continue;
                if(Wall(z.Center,z.y-8,x,y-z.h-8))continue;
                if(cost<score){score=cost;landing=s;}
            }
            if(landing==null)return false;
            z.vy=-620;z.vx=dir*215;z.grounded=false;z.jumpCooldown=1.15f;return true;
        }
        static readonly int[,] Links={{0,1,17},{1,2,17},{1,3,21},{1,4,24},{2,5,21},{2,6,21},{3,4,35},{5,6,19}};
        void Corpse(Enemy z,float dt)
        {
            z.deathTime+=dt;
            if(!z.willReleased&&z.deathTime>=1.25f){z.willReleased=true;game.CollectWill(z.type=="axe"?25:z.type=="bow"?15:12);}
            if(z.corpse==null||z.deathTime>1.5f)return;
            foreach(var n in z.corpse)n.Integrate(dt,0,1100,.98f);
            for(int pass=0;pass<6;pass++)
            {
                for(int j=0;j<Links.GetLength(0);j++)ClothNode.Constrain(z.corpse[Links[j,0]],z.corpse[Links[j,1]],Links[j,2]*z.h/62,false);
                foreach(var n in z.corpse)n.Ground(game.Solids,2,15);
            }
        }
        public static float HurtHeight(Body b){return b.action!=null&&b.action.kind=="dodge"?b.h*.55f:b.h;}
        public static bool Hits(Strike s,Body b){float height=HurtHeight(b);return BoxFraction(s.x,s.y,s.ex,s.ey,b.x-s.pad,b.Feet-height-s.pad,b.w+s.pad*2,height+s.pad*2).HasValue;}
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
