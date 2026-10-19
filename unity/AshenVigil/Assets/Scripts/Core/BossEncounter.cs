using System;
using System.Collections.Generic;

namespace AshenVigil.Core
{
    public enum BossSpell { CursedBolts, BoneEruption, TentacleSweep, HungerRitual, FallingEmbers }
    public enum HazardKind { Bolt, Bone, Ember }
    public sealed class BossHazard
    {
        public bool alive;
        public HazardKind kind;
        public string id;
        public float x,y,vx,vy,age,delay,life,radius;
        public int damage;
    }
    // Independent encounter clock, committed targets and bounded reusable spell slots.
    public sealed class BossEncounter
    {
        public const float Left=17980,Right=20140,Floor=1460,Trigger=18070;
        public const int MaxHealth=1600;
        public const string VictoryFlag="gatekeeper-defeated",RoadFlag="boss-road-open";
        readonly GameSimulation game;
        public readonly Body Body=new Body{w=180,h=300};
        public readonly BossHazard[] Hazards=new BossHazard[24];
        public int Health {get;private set;}
        public bool Active {get;private set;}
        public bool Defeated {get;private set;}
        public bool Casting {get;private set;}
        public BossSpell Spell {get;private set;}
        public float Clock {get;private set;}
        public float TargetX {get;private set;}
        public float TargetY {get;private set;}
        public float DefeatTime {get;private set;}
        float cooldown;
        int sequence,serial;
        bool committed,contactSpent;
        public float Windup {get{return Spell==BossSpell.CursedBolts?1.15f:Spell==BossSpell.BoneEruption?1.25f:Spell==BossSpell.TentacleSweep?1.35f:Spell==BossSpell.HungerRitual?1.6f:1.4f;}}
        public float Duration {get{return Spell==BossSpell.CursedBolts?.65f:Spell==BossSpell.BoneEruption?.8f:Spell==BossSpell.TentacleSweep?.5f:Spell==BossSpell.HungerRitual?1.8f:1.2f;}}
        public float Recovery {get{return Spell==BossSpell.TentacleSweep?1.8f:Spell==BossSpell.HungerRitual||Spell==BossSpell.FallingEmbers?2f:1.5f;}}
        public bool Attacking {get{return Casting&&Clock>=Windup&&Clock<Windup+Duration;}}
        public bool Recovering {get{return Casting&&Clock>=Windup+Duration;}}
        public BossEncounter(GameSimulation game)
        {this.game=game;for(int i=0;i<Hazards.Length;i++)Hazards[i]=new BossHazard();Reset();}
        public void Reset()
        {
            Active=Casting=false;Defeated=game.State.flags.Contains(VictoryFlag);Health=Defeated?0:MaxHealth;
            Clock=0;DefeatTime=Defeated?99:0;cooldown=1.3f;sequence=serial=0;ClearHazards();
            Body.x=18720;Body.y=Floor-Body.h;Body.facing=-1;Body.vx=0;
        }
        void ClearHazards(){foreach(var h in Hazards)h.alive=false;}
        public void Abort(){Active=Casting=false;ClearHazards();game.RefreshSolids();}
        public void Update(float dt)
        {
            if(Defeated){DefeatTime+=dt;return;}
            if(game.Dead)return;
            var p=game.Player;
            if(!Active)
            {
                if(game.State.flags.Contains(RoadFlag)&&p.Center>=Trigger&&p.Center<Right&&Math.Abs(p.Feet-Floor)<150)
                {Active=true;cooldown=1.3f;game.RefreshSolids();game.Emit("boss-start");}
                else return;
            }
            // Read blade contacts through the same swept line and per-strike hit set as undead.
            var blade=CombatSystem.Blade(p);
            if(blade.HasValue&&!p.action.hits.Contains("gatekeeper")&&CombatSystem.Hits(blade.Value,Body))
            {
                p.action.hits.Add("gatekeeper");int damage=CombatSystem.PlayerDamage(game);
                Health=Math.Max(0,Health-damage);game.Emit("enemy-hit");
                if(Health==0){Win();return;}
            }
            if(Casting)
            {
                Clock+=dt;
                if(!committed)
                {
                    TargetX=Maths.Clamp(p.Center+p.vx*.15f,Left+90,Right-90);TargetY=p.Feet-p.h*.6f;
                    Body.facing=TargetX>=Body.Center?1:-1;
                    if(Clock>=Windup-.45f){committed=true;PrepareHazards();}
                }
                if(Attacking&&Spell==BossSpell.HungerRitual)
                {
                    float distance=Math.Abs(Body.Center-p.Center);
                    if(distance<520&&distance>65)p.knockback+=Math.Sign(Body.Center-p.Center)*110*dt;
                    if(Clock>=Windup+Duration-.22f&&!contactSpent&&distance<135&&Math.Abs(p.Feet-Floor)<190)
                        Contact("hunger",32);
                }
                if(Attacking&&Spell==BossSpell.TentacleSweep&&!contactSpent&&CombatSystem.Hits(Sweep(),p))Contact("sweep",26);
                if(Clock>=Windup+Duration+Recovery){Casting=false;cooldown=.45f;}
            }
            else
            {
                cooldown-=dt;float dx=p.Center-Body.Center;Body.facing=dx>=0?1:-1;
                Body.vx=Math.Abs(dx)>165?Math.Sign(dx)*75:0;
                Body.x=Maths.Clamp(Body.x+Body.vx*dt,Left+180,Right-Body.w-180);
                if(cooldown<=0)StartSpell((BossSpell)(sequence++%5));
            }
            for(int i=0;i<Hazards.Length;i++)UpdateHazard(Hazards[i],dt);
        }
        void StartSpell(BossSpell spell)
        {Spell=spell;Clock=0;Casting=true;committed=contactSpent=false;serial++;Body.vx=0;game.Emit("boss-cast");}
        void PrepareHazards()
        {
            for(int i=0;i<3;i++)
            {
                if(Spell==BossSpell.CursedBolts)
                {
                    float x=Body.Center+Body.facing*88,y=Floor-150,dx=TargetX-x,dy=TargetY-y,d=Math.Max(1,Maths.Distance(dx,dy));
                    Spawn(HazardKind.Bolt,x,y,dx/d*430,dy/d*430,.45f+i*.20f,3.5f,12,18,i);
                }
                if(Spell==BossSpell.BoneEruption)Spawn(HazardKind.Bone,Maths.Clamp(TargetX+(i-1)*135,Left+65,Right-65),Floor,0,0,.45f+i*.16f,.48f,22,22,i);
                if(Spell==BossSpell.FallingEmbers)Spawn(HazardKind.Ember,Maths.Clamp(TargetX+(i-1)*190,Left+65,Right-65),Floor-520,0,420,.45f+i*.27f,2,24,24,i);
            }
        }
        void Spawn(HazardKind kind,float x,float y,float vx,float vy,float delay,float life,float radius,int damage,int index)
        {
            foreach(var h in Hazards)if(!h.alive)
            {h.alive=true;h.kind=kind;h.x=x;h.y=y;h.vx=vx;h.vy=vy;h.age=0;h.delay=delay;h.life=life;h.radius=radius;h.damage=damage;h.id="keeper:"+serial+":"+index;break;}
        }
        void UpdateHazard(BossHazard h,float dt)
        {
            if(!h.alive)return;h.age+=dt;if(h.age<h.delay)return;
            if(h.age>=h.delay+h.life){h.alive=false;return;}
            float x=h.x,y=h.y;h.x+=h.vx*dt;h.y+=h.vy*dt;
            Strike strike=h.kind==HazardKind.Bone?new Strike{x=h.x,y=Floor,ex=h.x,ey=Floor-130,pad=h.radius}:
                new Strike{x=x,y=y,ex=h.x,ey=h.y,pad=h.radius};
            if(CombatSystem.Hits(strike,game.Player))
            {game.Combat.Receive(h.id,h.damage,h.x<game.Player.Center?1:-1);h.alive=false;}
            if(h.kind!=HazardKind.Bone&&(h.y>Floor+15||h.x<Left||h.x>Right))h.alive=false;
        }
        void Contact(string name,int damage)
        {contactSpent=true;game.Combat.Receive("keeper:"+serial+":"+name,damage,Body.Center<game.Player.Center?1:-1);}
        public Strike Sweep()
        {
            float t=Maths.Clamp((Clock-Windup)/Duration,0,1),length=90+Maths.Sin(t*(float)Math.PI)*240;
            return new Strike{x=Body.Center,y=Floor-34,ex=Body.Center+Body.facing*length,ey=Floor-34,pad=16};
        }
        void Win()
        {
            Active=Casting=false;Defeated=true;DefeatTime=0;ClearHazards();
            if(!game.State.flags.Contains(VictoryFlag))
            {game.State.flags.Add(VictoryFlag);game.State.finished=true;game.CollectWill(60);game.State.heals+=2;}
            game.RefreshSolids();game.Emit("boss-victory");game.Emit("save");
        }
    }
    public static class BossWorld
    {
        // Extend a copy of the exported map so browser content and imported save IDs stay intact.
        public static WorldData Expand(WorldData source)
        {
            if(Array.Exists(source.platforms,s=>s.id=="keeper-floor"))return source;
            var platforms=new List<Surface>(source.platforms);platforms.RemoveAll(s=>s.id=="sealed-road-wall");
            platforms.Add(new Surface{id="keeper-floor",x=17600,y=1460,w=2700,h=890,kind="crypt"});
            platforms.Add(new Surface{id="keeper-end-wall",x=20200,y=300,w=280,h=2050,kind="wall"});
            var gates=new List<Surface>(source.gates);gates.Add(new Surface{id="sealed-road-wall",x=17600,y=250,w=65,h=2100,flag=BossEncounter.RoadFlag});
            var objects=new List<WorldObject>();
            foreach(var o in source.objects)
            {
                if(o.id=="vigil-inscription"||o.id=="hall-entrance-note")objects.Add(new WorldObject{id=o.id,type=o.type,x=o.x,y=o.y,title=o.title,text="The seal yields to a living hand. Rest at the flame beyond it, then cross the inner arch. The Gatekeeper's spells follow a rhythm: read the omen, evade the strike, punish the silence."});
                else objects.Add(o);
            }
            objects.Add(new WorldObject{id="keeper-flame",type="flame",x=17810,y=1460,name="The Sealed Threshold",terrainId="keeper-floor"});
            objects.Add(new WorldObject{id="keeper-arch",type="arch",x=17980,y=1460,w=220,h=620});
            objects.Add(new WorldObject{id="keeper-hall",type="hall",x=19050,y=1460,w=2500});
            objects.Add(new WorldObject{id="keeper-far-door",type="arch",x=20150,y=1460,w=260,h=700});
            for(int i=0;i<5;i++)
            {objects.Add(new WorldObject{id="keeper-column-"+i,type="great-column",x=18100+i*470,y=1460,h=850});objects.Add(new WorldObject{id="keeper-lamp-"+i,type="hanging-lantern",x=18270+i*460,y=1050});}
            var regions=(Region[])source.regions.Clone();var last=regions[regions.Length-1];
            regions[regions.Length-1]=new Region{id=last.id,name=last.name,numeral=last.numeral,tone=last.tone,description=last.description,x=last.x,end=20480,maxY=last.maxY};
            return new WorldData{width=20480,height=source.height,version=source.version,spawn=source.spawn,regions=regions,platforms=platforms.ToArray(),gates=gates.ToArray(),objects=objects.ToArray(),ladders=source.ladders,items=source.items,encounters=source.encounters,moves=source.moves};
        }
    }
}
