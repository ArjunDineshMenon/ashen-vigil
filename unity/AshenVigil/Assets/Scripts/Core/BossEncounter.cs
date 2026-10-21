using System;
using System.Collections.Generic;

namespace AshenVigil.Core
{
    public enum BossSpell { CursedBolts, BoneEruption, TentacleSweep, HungerRitual, FallingEmbers, Repulse }
    public enum HazardKind { Bolt, Bone, Ember, Shockwave }
    public sealed class BossHazard
    {
        public bool alive,impact,spent;
        public HazardKind kind;
        public string id;
        public float x,y,vx,vy,age,delay,life,radius;
        public int damage;
    }
    // Independent encounter clock, committed targets and bounded reusable spell slots.
    public sealed class BossEncounter
    {
        public const float Left=17980,Right=20140,Floor=1460,Trigger=18070;
        public const int MaxHealth=2400;
        public const float TransformationDuration=4.5f;
        public const string VictoryFlag="gatekeeper-defeated",RoadFlag="boss-road-open";
        readonly GameSimulation game;
        public readonly Body Body=new Body{w=230,h=350};
        public readonly BossHazard[] Hazards=new BossHazard[64];
        public int Health {get;private set;}
        public bool Active {get;private set;}
        public bool Defeated {get;private set;}
        public bool Casting {get;private set;}
        public BossSpell Spell {get;private set;}
        public float Clock {get;private set;}
        public float TargetX {get;private set;}
        public float TargetY {get;private set;}
        public float DefeatTime {get;private set;}
        public bool Transforming {get;private set;}
        public bool Enraged {get;private set;}
        public bool Jumping {get;private set;}
        public float TransformTime {get;private set;}
        public float Impact {get;private set;}
        public float CloseTime {get;private set;}
        public float LandingCompression {get;private set;}
        float cooldown,repulseCooldown,jumpCooldown;
        int serial,bagIndex=5,lastSpell=-1;
        readonly int[] bag={0,1,2,3,4};
        Random random=new Random();
        bool committed,released,contactSpent;
        public float Windup {get{return (Spell==BossSpell.Repulse?.28f:Spell==BossSpell.HungerRitual?1.1f:Spell==BossSpell.FallingEmbers?.75f:.72f)*(Enraged?.78f:1);}}
        public float Duration {get{return Spell==BossSpell.Repulse?.3f:Spell==BossSpell.CursedBolts?.85f:Spell==BossSpell.BoneEruption?.95f:Spell==BossSpell.TentacleSweep?.55f:Spell==BossSpell.HungerRitual?1.5f:2.5f;}}
        public float Recovery {get{return (Spell==BossSpell.Repulse?.7f:Spell==BossSpell.HungerRitual?1.5f:1.3f)*(Enraged?.75f:1);}}
        public bool Attacking {get{return Casting&&Clock>=Windup&&Clock<Windup+Duration;}}
        public bool Recovering {get{return Casting&&Clock>=Windup+Duration;}}
        public BossEncounter(GameSimulation game)
        {this.game=game;for(int i=0;i<Hazards.Length;i++)Hazards[i]=new BossHazard();Reset();}
        public void Reset()
        {
            Active=Casting=false;Defeated=game.State.flags.Contains(VictoryFlag);Health=Defeated?0:MaxHealth;
            Clock=TransformTime=CloseTime=Impact=LandingCompression=0;DefeatTime=Defeated?99:0;cooldown=1;serial=0;bagIndex=5;lastSpell=-1;ClearHazards();
            Enraged=Transforming=Jumping=false;repulseCooldown=0;jumpCooldown=2;
            random=new Random(unchecked(Environment.TickCount+game.State.deaths*7919));
            Body.w=230;Body.h=350;Body.x=18720;Body.y=Floor-Body.h;Body.facing=-1;Body.vx=Body.vy=0;Body.grounded=true;
        }
        void ClearHazards(){foreach(var h in Hazards)h.alive=false;}
        public void Abort(){Active=Casting=Transforming=Jumping=false;ClearHazards();game.RefreshSolids();}
        public void OpenApproach()
        {
            if(game.State.flags.Contains(RoadFlag))return;
            var p=game.Player;
            // The campaign road continues through the old endpoint without a menu or teleport.
            if(p.Center<17360||p.Center>=Left||Math.Abs(p.Feet-Floor)>150)return;
            game.State.flags.Add(RoadFlag);game.RefreshSolids();
            game.Emit("message","The gates yield. Rest at the flame, then cross the inner arch.");game.Emit("save");
        }
        public void Reseed(int seed){random=new Random(seed);bagIndex=5;lastSpell=-1;}
        public void SkipTransformation(){if(Transforming&&TransformTime>=.5f)FinishTransformation();}
        void FinishTransformation()
        {
            float center=Body.Center,feet=Body.Feet;Body.w=276;Body.h=420;Body.x=center-Body.w/2;Body.y=feet-Body.h;
            Transforming=false;Enraged=true;TransformTime=TransformationDuration;cooldown=.8f;game.Player.invulnerable=Math.Max(game.Player.invulnerable,1);game.Emit("boss-enraged");Impact=1;
        }
        void Transform()
        {
            Transforming=true;TransformTime=0;Casting=false;ClearHazards();CloseTime=0;
            if(!Jumping)Body.vx=0;
            game.Player.action=null;game.Player.vx=game.Player.vy=game.Player.knockback=0;game.EndFocus();game.Emit("boss-transform");
        }
        public void Update(float dt)
        {
            Impact=Math.Max(0,Impact-dt*2.5f);LandingCompression=Math.Max(0,LandingCompression-dt*3);
            if(Defeated){DefeatTime+=dt;return;}
            if(game.Dead)return;
            if(Transforming){TransformTime+=dt;MoveBody(dt);if(TransformTime>=TransformationDuration)FinishTransformation();return;}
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
                if(!Enraged&&Health<=MaxHealth/2){Health=MaxHealth/2;Transform();return;}
                if(Health==0){Win();return;}
            }
            repulseCooldown=Math.Max(0,repulseCooldown-dt);jumpCooldown=Math.Max(0,jumpCooldown-dt);
            float proximity=Math.Abs(p.Center-Body.Center);
            CloseTime=proximity<250&&Math.Abs(p.Feet-Body.Feet)<150?CloseTime+dt:Math.Max(0,CloseTime-dt*2);
            if(!Jumping&&CloseTime>(Enraged?2.2f:3f)&&repulseCooldown<=0)
            {StartSpell(BossSpell.Repulse);CloseTime=0;repulseCooldown=5;}
            if(Jumping){MoveBody(dt);for(int i=0;i<Hazards.Length;i++)UpdateHazard(Hazards[i],dt);return;}
            if(Casting)
            {
                Clock+=dt;
                if(!committed)
                {
                    TargetX=Maths.Clamp(p.Center+p.vx*(Enraged?.24f:.15f),Left+90,Right-90);TargetY=p.Feet-p.h*.6f;
                    Body.facing=TargetX>=Body.Center?1:-1;
                    if(Clock>=Windup-.12f)committed=true;
                }
                if(!released&&Clock>=Windup){released=true;PrepareHazards();game.Emit("boss-release");}
                if(Attacking&&Spell==BossSpell.HungerRitual)
                {
                    float distance=Math.Abs(Body.Center-p.Center);
                    if(distance<750&&distance>65)p.knockback+=Math.Sign(Body.Center-p.Center)*(Enraged?230:170)*dt;
                    if(Clock>=Windup+Duration-.22f&&!contactSpent&&distance<210&&Math.Abs(p.Feet-Floor)<240)
                        Contact("hunger",38);
                }
                if(Attacking&&Spell==BossSpell.Repulse&&!contactSpent&&proximity<360&&Math.Abs(p.Feet-Body.Feet)<220)
                {
                    contactSpent=true;int direction=p.Center<Body.Center?-1:1;
                    if(game.Combat.Receive("keeper:"+serial+":repulse",Damage(14),direction)=="hit")
                    {p.vx=direction*980;p.vy=-360;p.knockback=direction*150;p.grounded=false;p.stagger=.65f;Impact=.75f;game.Emit("boss-impact");}
                }
                if(Attacking&&Spell==BossSpell.TentacleSweep&&!contactSpent&&CombatSystem.Hits(Sweep(),p))Contact("sweep",30);
                if(Clock>=Windup+Duration+Recovery){Casting=false;cooldown=Enraged?.15f:.25f;}
            }
            else
            {
                cooldown-=dt;float dx=p.Center-Body.Center;Body.facing=dx>=0?1:-1;
                float desired=Math.Abs(dx)>185?Math.Sign(dx)*(Enraged?185:110):0;
                Body.vx+=Maths.Clamp(desired-Body.vx,-380*dt,380*dt);MoveBody(dt);
                if(cooldown<=0)
                {
                    if(jumpCooldown<=0&&random.NextDouble()<(Enraged?.65:.40))BeginJump();
                    else StartSpell(NextSpell());
                }
            }
            for(int i=0;i<Hazards.Length;i++)UpdateHazard(Hazards[i],dt);
        }
        void StartSpell(BossSpell spell)
        {Spell=spell;Clock=0;Casting=true;committed=released=contactSpent=false;serial++;Body.vx=0;game.Emit("boss-cast");}
        int Damage(int amount){return (int)Math.Round(amount*.85f*(Enraged?1.25f:1));}
        BossSpell NextSpell()
        {
            if(bagIndex>=5)
            {
                for(int i=4;i>0;i--){int j=random.Next(i+1),v=bag[i];bag[i]=bag[j];bag[j]=v;}
                if(bag[0]==lastSpell){int v=bag[0];bag[0]=bag[1];bag[1]=v;}bagIndex=0;
            }
            lastSpell=bag[bagIndex++];return (BossSpell)lastSpell;
        }
        void BeginJump()
        {
            Jumping=true;Casting=false;Body.grounded=false;Body.vy=Enraged?-790:-700;
            float target=Maths.Clamp(game.Player.Center+(random.Next(2)==0?-240:240),Left+220,Right-220);
            Body.vx=Maths.Clamp((target-Body.Center)/(2*-Body.vy/1700),-680,680);jumpCooldown=Enraged?2.7f:4;game.Emit("boss-jump");
        }
        void MoveBody(float dt)
        {
            Body.x=Maths.Clamp(Body.x+Body.vx*dt,Left+100,Right-Body.w-100);
            if(!Jumping)return;
            Body.vy+=1700*dt;Body.y+=Body.vy*dt;
            if(Body.Feet>=Floor)
            {
                Body.y=Floor-Body.h;Body.vx=Body.vy=0;Body.grounded=true;Jumping=false;LandingCompression=1;Impact=1;cooldown=.28f;
                game.Emit("boss-land");serial++;
                if(!Transforming)Spawn(HazardKind.Shockwave,Body.Center,Floor-15,0,0,0,.45f,50,28,0);
            }
        }
        void PrepareHazards()
        {
            int count=Spell==BossSpell.FallingEmbers?14:Enraged?7:5;
            for(int i=0;i<count;i++)
            {
                if(Spell==BossSpell.CursedBolts)
                {
                    float x=Body.Center+Body.facing*100,y=Body.Feet-175,angle=(float)Math.Atan2(TargetY-y,TargetX-x)+(i-count/2)*.14f,speed=Enraged?600:510;
                    Spawn(HazardKind.Bolt,x,y,Maths.Cos(angle)*speed,Maths.Sin(angle)*speed,i*.09f,3.5f,Enraged?35:28,24,i);
                }
                if(Spell==BossSpell.BoneEruption)Spawn(HazardKind.Bone,Maths.Clamp(TargetX,Left+65+count/2*165,Right-65-count/2*165)+(i-count/2)*165,Floor,0,0,i*.10f,.55f,34,28,i);
                if(Spell==BossSpell.FallingEmbers)
                {
                    // Every lane of the arena is covered over the shower, in staggered timing.
                    float x=Left+85+i*(Right-Left-170)/(count-1);
                    Spawn(HazardKind.Ember,x,Floor-900,random.Next(-28,29),Enraged?330:260,(float)random.NextDouble()*.85f,3.5f,Enraged?88:72,34,i);
                }
            }
        }
        void Spawn(HazardKind kind,float x,float y,float vx,float vy,float delay,float life,float radius,int damage,int index)
        {
            foreach(var h in Hazards)if(!h.alive)
            {h.alive=true;h.impact=h.spent=false;h.kind=kind;h.x=x;h.y=y;h.vx=vx;h.vy=vy;h.age=0;h.delay=delay;h.life=life;h.radius=radius;h.damage=Damage(damage);h.id="keeper:"+serial+":"+index;break;}
        }
        void UpdateHazard(BossHazard h,float dt)
        {
            if(!h.alive)return;h.age+=dt;if(h.age<h.delay)return;
            if(h.age>=h.delay+h.life){h.alive=false;return;}
            float x=h.x,y=h.y;
            if(h.kind==HazardKind.Ember&&!h.impact)h.vy+=680*dt;
            h.x+=h.vx*dt;h.y+=h.vy*dt;
            if(h.kind==HazardKind.Ember&&!h.impact&&h.y>=Floor-h.radius*.3f)
            {h.impact=true;h.x=Maths.Clamp(h.x,Left,Right);h.y=Floor-12;h.vx=h.vy=0;h.age=h.delay=0;h.life=.35f;h.radius*=1.25f;Impact=Math.Max(Impact,.6f);game.Emit("boss-impact");}
            if(h.kind==HazardKind.Shockwave)h.radius=50+(h.age-h.delay)*620;
            Strike strike=h.kind==HazardKind.Bone?new Strike{x=h.x,y=Floor,ex=h.x,ey=Floor-210,pad=h.radius}:
                new Strike{x=x,y=y,ex=h.x,ey=h.y,pad=h.radius};
            if(h.kind==HazardKind.Shockwave)strike=new Strike{x=h.x-h.radius,y=Floor-20,ex=h.x+h.radius,ey=Floor-20,pad=18};
            if(!h.spent&&CombatSystem.Hits(strike,game.Player))
            {
                h.spent=true;game.Combat.Receive(h.id,h.damage,h.x<game.Player.Center?1:-1);
                if(h.kind==HazardKind.Bolt)h.alive=false;
            }
            if(h.kind==HazardKind.Bolt&&(h.y>Floor+15||h.x<Left||h.x>Right))h.alive=false;
        }
        void Contact(string name,int damage)
        {contactSpent=true;game.Combat.Receive("keeper:"+serial+":"+name,Damage(damage),Body.Center<game.Player.Center?1:-1);Impact=Math.Max(Impact,.35f);}
        public Strike Sweep()
        {
            float t=Maths.Clamp((Clock-Windup)/Duration,0,1),length=130+Maths.Sin(t*(float)Math.PI)*330;
            return new Strike{x=Body.Center,y=Body.Feet-40,ex=Body.Center+Body.facing*length,ey=Body.Feet-40,pad=23};
        }
        void Win()
        {
            Active=Casting=Jumping=false;Defeated=true;DefeatTime=0;ClearHazards();Impact=1;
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
                if(o.id=="vigil-inscription"||o.id=="hall-entrance-note")objects.Add(new WorldObject{id=o.id,type=o.type,x=o.x,y=o.y,title=o.title,text="Follow the hall east. The gates yield as you approach. Rest at the flame beyond them, then cross the inner arch to face the Gatekeeper. This road continues beyond his vigil."});
                else objects.Add(o);
            }
            objects.Add(new WorldObject{id="keeper-flame",type="flame",x=17810,y=1460,name="The Sealed Threshold",terrainId="keeper-floor"});
            objects.Add(new WorldObject{id="keeper-road-arch",type="arch",x=17600,y=1460,w=280,h=780});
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
