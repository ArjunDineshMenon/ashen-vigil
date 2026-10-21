using System;
using System.Collections.Generic;

namespace AshenVigil.Core
{
    // Pixel coordinates and a 120 Hz clock retain the browser controller's tuning.
    // Unity presentation converts pixels to metres; simulation has no Unity dependency.
    public sealed class GameSimulation
    {
        public readonly WorldData World;
        public SaveData State;
        public Body Player;
        public readonly List<Surface> Solids=new List<Surface>();
        public readonly List<GameEvent> Events=new List<GameEvent>();
        public readonly CombatSystem Combat;
        public readonly BossEncounter Boss;
        public readonly ExileStory Story;
        public readonly FurnaceHazards Furnace;
        public ClothSimulation Cape=new ClothSimulation();
        public float Time;
        public bool Dead {get;private set;}
        public float DeathTime {get;private set;}
        public const float DeathReveal=1.8f,DeathBlackout=1f;
        public const float RollDuration=.44f;
        public const float FocusRate=.45f;
        public const int SpecialCost=50;
        // Real-time duration: slowing the simulation must not extend itself indefinitely.
        public float FocusRemaining;
        public float SimulationRate {get{return FocusRemaining>0?FocusRate:1;}}
        public void PerfectFocus(){FocusRemaining=Player.action!=null&&Player.action.kind=="dodge"?Math.Max(0,RollDuration-Player.action.time)/FocusRate:.18f;}
        public void EndFocus(){FocusRemaining=0;}
        public WorldObject Near;
        public Region Region;
        double accumulator;
        Controls pending;

        public GameSimulation(WorldData world,SaveData state=null)
        {
            World=FurnaceWorld.Expand(ExileWorld.Expand(BossWorld.Expand(world)));State=Sanitize(state);RefreshSolids();Player=MakePlayer();
            Combat=new CombatSystem(this);Boss=new BossEncounter(this);Story=new ExileStory(this);Furnace=new FurnaceHazards(this);Region=World.RegionAt(Player.Center,Player.Feet);
        }
        SaveData Sanitize(SaveData s)
        {
            if(s==null || s.version!=World.version)return new SaveData();
            s.inventory=s.inventory??new List<string>();s.opened=s.opened??new List<string>();
            s.flags=s.flags??new List<string>();s.visited=s.visited??new List<string>();
            s.equipped=s.equipped??new Equipment();
            s.inventory.RemoveAll(id=>Array.Find(World.items,i=>i.id==id)==null);
            s.opened.RemoveAll(id=>Array.Find(World.objects,o=>o.id==id)==null);
            s.flags.RemoveAll(id=>id!="dungeon-open"&&id!="shortcut-open"&&id!="bell-rung"&&id!=BossEncounter.RoadFlag&&id!=BossEncounter.VictoryFlag&&id!=ExileStory.Exiled&&id!=ExileStory.Gift&&id!=FurnaceWorld.Complete);
            s.finished=s.flags.Contains(BossEncounter.VictoryFlag);
            s.visited.RemoveAll(id=>Array.Find(World.regions,r=>r.id==id)==null);
            if(Array.Find(World.objects,o=>o.id==s.checkpoint&&o.type=="flame")==null)s.checkpoint=null;
            if(!s.inventory.Contains(s.equipped.sword)||Array.Find(World.items,i=>i.id==s.equipped.sword&&i.slot=="sword")==null)s.equipped.sword=null;
            if(!s.inventory.Contains(s.equipped.armor)||Array.Find(World.items,i=>i.id==s.equipped.armor&&i.slot=="armor")==null)s.equipped.armor=null;
            s.health=100;s.heals=(int)Maths.Clamp(s.heals,0,99);s.deaths=Math.Max(0,s.deaths);s.will=(int)Maths.Clamp(s.will,0,100);
            if(float.IsNaN(s.elapsed)||float.IsInfinity(s.elapsed)||s.elapsed<0)s.elapsed=0;
            return s;
        }
        public void RefreshSolids()
        {
            Solids.Clear();
            foreach(var s in World.platforms)if(string.IsNullOrEmpty(s.flag)||State.flags.Contains(s.flag))Solids.Add(s);
            foreach(var s in World.gates)if(!State.flags.Contains(s.flag))Solids.Add(s);
            if(Boss!=null&&Boss.Active)Solids.Add(new Surface{id="keeper-arena-lock",x=BossEncounter.Left,y=-1000,w=40,h=2460,kind="wall"});
        }
        Body MakePlayer()
        {
            var cp=Array.Find(World.objects,o=>o.id==State.checkpoint);
            float x=cp==null?World.spawn.x:cp.x;
            var support=Array.Find(World.platforms,s=>s.id==(cp==null?"spawn-ground":cp.terrainId));
            var body=new Body{x=x};
            body.y=(support!=null?support.Height(body.Center):(cp==null?640:cp.y))-body.h;
            return body;
        }
        public void Emit(string type,string text=null,string title=null){Events.Add(new GameEvent(type,text,title));}
        public void Begin(string kind,int combo=0)
        {
            Player.action=new ActionState{kind=kind,facing=Player.facing,combo=combo,move=combo};Player.buffer=0;
            if(kind=="swing"&&Player.specialReady){Player.action.empowered=true;Player.specialReady=false;}
            Emit(kind=="rest"?"rest-start":kind);
        }
        public void ClearInput(){accumulator=0;pending=new Controls();}
        public void Update(float dt,Controls input)
        {
            if(float.IsNaN(dt)||float.IsInfinity(dt)||dt<=0)return;
            if(Story.Active)
            {float elapsedStory=Math.Min(dt,.1f);Time+=elapsedStory;State.elapsed+=elapsedStory;Story.Update(elapsedStory,input.skip);pending=new Controls();accumulator=0;return;}
            if(Dead)
            {
                // Death presentation uses real elapsed time, independently of perfect-dodge focus.
                float elapsedDeath=Math.Min(dt,.1f);DeathTime+=elapsedDeath;Time+=elapsedDeath;State.elapsed+=elapsedDeath;
                pending=new Controls();accumulator=0;
                if(DeathTime>=DeathReveal+DeathBlackout)Respawn(false);
                return;
            }
            pending.jump|=input.jump;pending.jumpRelease|=input.jumpRelease;pending.dash|=input.dash;
            pending.attack|=input.attack;pending.interact|=input.interact;pending.heal|=input.heal;pending.special|=input.special;pending.skip|=input.skip;
            float elapsed=Math.Min(dt,.1f);
            float slow=Math.Min(elapsed,FocusRemaining);
            accumulator+=slow*FocusRate+(elapsed-slow);
            FocusRemaining=Math.Max(0,FocusRemaining-elapsed);
            const double tick=1.0/120;
            while(accumulator+1e-10>=tick)
            {
                input.jump=pending.jump;input.jumpRelease=pending.jumpRelease;input.dash=pending.dash;
                input.attack=pending.attack;input.interact=pending.interact;input.heal=pending.heal;input.special=pending.special;input.skip=pending.skip;
                Step((float)tick,input);pending=new Controls();input.ClearEdges();accumulator-=tick;
                if(Dead||Story.Active){accumulator=0;break;}
            }
        }
        void AdvanceAction(float dt,Controls input)
        {
            var p=Player;p.actionCooldown=Math.Max(0,p.actionCooldown-dt);
            if(p.action!=null)
            {
                var a=p.action;a.time+=dt;
                if(a.kind=="swing")
                {
                    var move=SwordMotion.Get(a);
                    if(SwordMotion.Leap(a)&&!a.launched&&a.time>=.16f&&p.grounded&&a.time<move.windup)
                    {
                        a.launched=true;p.vy=-410;p.vx=a.facing*160;p.grounded=false;p.jumps=Math.Max(1,p.jumps);
                        p.coyote=p.buffer=0;Emit("jump");
                    }
                    if(input.attack&&SwordMotion.CanChain(a)&&a.time>=.06f)a.queued=true;
                    if(!a.struck&&a.time>=move.windup){a.struck=true;Emit("sword-swing");}
                    if(a.time>=(a.queued?move.windup+move.active+move.recovery*.55f:move.Duration))
                    {
                        if(a.queued){float entry=SwordMotion.Angle(a);Begin("swing",a.combo+1);p.action.family=a.family;p.action.move=SwordMotion.ChainMove(a.family,a.combo+1);p.action.entryAngle=entry;}
                        else{p.action=null;p.actionCooldown=.09f;}
                        input.attack=false;
                    }
                }
                else if(a.kind=="dodge"&&a.time>=RollDuration){p.action=null;p.actionCooldown=0;EndFocus();}
                else if(a.kind=="rest")
                {
                    if(!a.restored&&a.time>=.65f){a.restored=true;State.health=100;Emit("message","Resting at "+a.name+" · health restored");Emit("save");}
                    if(a.time>=2.45f)p.action=null;
                }
            }
            if(p.action==null&&p.stagger<=0&&p.actionCooldown<=0&&input.attack&&!p.climbing&&p.dash<=0)
            {
                if(!string.IsNullOrEmpty(State.equipped.sword)){Begin("swing");p.action.family=input.up?1:input.down?2:!p.grounded?3:0;p.action.move=SwordMotion.ChainMove(p.action.family,0);}
                else Emit("message","Find the watchman’s sword to draw steel.");
            }
        }
        void Step(float dt,Controls input)
        {
            Time+=dt;State.elapsed+=dt;
            if(Boss.Transforming)
            {
                if(input.skip)Boss.SkipTransformation();else Boss.Update(dt);
                Player.buffer=Player.dash=0;Cape.Update(dt,Time,Player,BodyPose.Traveler(Player,Time).CapeAnchor(Player),Solids);return;
            }
            var p=Player;float oldX=p.x,oldY=p.y,oldVX=p.vx;bool was=p.grounded;
            Boss.OpenApproach();
            p.stagger=Math.Max(0,p.stagger-dt);
            // Dodge gets priority over attacks, recovery, resting and hit stagger.
            bool dodgeStarted=false;
            if(input.dash&&p.dashCooldown<=0&&(p.grounded||!p.airDashed)&&(p.action==null||p.action.kind!="dodge"))
            {
                int direction=(input.right?1:0)-(input.left?1:0);if(direction!=0)p.facing=direction;
                p.action=null;p.actionCooldown=0;p.stagger=0;p.knockback=0;p.climbing=false;
                if(p.grounded)Begin("dodge");else{p.dash=.17f;p.airDashed=true;}
                p.dashCooldown=.52f;dodgeStarted=true;input.attack=false;Emit("dash");
            }
            if(input.special)PrimeSpecial();
            AdvanceAction(dt,input);bool locked=p.action!=null;
            if(locked)
            {
                input.jump=input.dash=input.up=input.down=input.interact=input.sprint=input.heal=false;
                if(p.action.kind!="swing")input.left=input.right=false;
            }
            if(p.stagger>0){input.left=input.right=input.up=input.down=input.jump=input.dash=input.attack=input.interact=input.heal=false;p.climbing=false;}
            p.dashCooldown=Math.Max(0,p.dashCooldown-dt);p.invulnerable=Math.Max(0,p.invulnerable-dt);
            p.drop=Math.Max(0,p.drop-dt);p.land=Math.Max(0,p.land-dt);
            p.vx+=p.knockback*dt*14;p.knockback*=(float)Math.Exp(-dt*14);
            p.buffer=input.jump?.14f:Math.Max(0,p.buffer-dt);p.coyote=was?.12f:Math.Max(0,p.coyote-dt);
            var ladder=Array.Find(World.ladders,l=>(string.IsNullOrEmpty(l.flag)||State.flags.Contains(l.flag))&&
                (string.IsNullOrEmpty(l.item)||State.inventory.Contains(l.item))&&p.x+p.w>l.x-20&&p.x<l.x+40&&p.Feet>=l.top&&p.y<l.bottom);
            if(ladder!=null&&(input.up||input.down)&&p.dash<=0)
            {
                p.climbing=true;p.vx=p.vy=0;p.x+=(ladder.x-p.w/2-p.x)*Math.Min(1,dt*14);
                p.y+=(input.down?1:-1)*205*dt;p.jumps=0;
            }
            else if(ladder==null||input.left||input.right)p.climbing=false;
            if(locked)p.climbing=false;
            if(p.buffer>0&&input.down&&was){p.drop=.25f;p.y+=5;p.buffer=0;p.grounded=false;}
            else if(p.buffer>0&&(p.coyote>0||p.climbing||p.jumps<2)&&p.dash<=0&&!locked)
            {
                bool first=p.coyote>0||p.climbing;p.vy=first?-655:-610;p.jumps=first?1:2;
                p.buffer=p.coyote=0;p.grounded=p.climbing=false;Emit("jump");
            }
            if(input.jumpRelease&&p.vy< -230&&!locked)p.vy*=.52f;
            if(!p.climbing)
            {
                if(p.action!=null&&p.action.kind=="dodge")
                {p.vx=p.action.facing*(510-220*SwordMotion.Ease(p.action.time/RollDuration));p.vy=Math.Min(1050,p.vy+1850*dt);}
                else if(p.dash>0){p.dash-=dt;p.vx=p.facing*730;p.vy=0;}
                else
                {
                    int dir=(input.right?1:0)-(input.left?1:0);
                    float scale=p.action!=null&&p.action.kind=="swing"?(p.grounded?.26f:.9f):1;
                    float target=dir*(input.sprint?445:105)*scale;
                    if(SwordMotion.Leap(p.action)&&p.action.launched&&!p.grounded)target=p.action.facing*160;
                    float accel=p.stagger>0?480:p.grounded?(dir==0||Math.Sign(p.vx)!=dir?2100:1900):1350;
                    p.vx+=Maths.Clamp(target-p.vx,-accel*dt,accel*dt);
                    if(p.action!=null&&p.action.kind=="swing"&&SwordMotion.Active(p.action)&&p.grounded)
                        p.vx+=p.action.facing*SwordMotion.Get(p.action).drive*dt*8;
                    if(dir!=0&&p.action==null)p.facing=dir;
                    if(p.action!=null&&p.action.kind=="rest")p.vx=0;
                    p.vy=Math.Min(1050,p.vy+1850*dt);
                }
                Move(p,dt,oldX,oldY,was,true);
            }
            p.phase+=Math.Abs(p.x-oldX)/(Math.Abs(p.vx)>200?190:70);
            float targetLean=Maths.Clamp(p.vx/1700+(p.vx-oldVX)/dt/18000,-.32f,.32f);
            p.lean+=(targetLean-p.lean)*(1-(float)Math.Exp(-dt*12));
            if(p.y>World.height){Die();return;}
            Furnace.Update(dt);if(Dead)return;
            Combat.Update(dt);if(Player!=p||Dead||Story.Active)return;
            Boss.Update(dt);if(Dead||Story.Active)return;
            Cape.Update(dt,Time,p,BodyPose.Traveler(p,Time).CapeAnchor(p),Solids);
            if(input.heal)Heal();
            Region=World.RegionAt(p.Center,p.Feet);
            if(!State.visited.Contains(Region.id)){State.visited.Add(Region.id);Emit("region",Region.name);Emit("save");}
            Near=null;float closest=83;
            foreach(var o in World.objects)
            {
                if(o.type!="flame"&&o.type!="chest"&&o.type!="key"&&o.type!="inscription"&&o.type!="door"&&o.type!="lever"&&o.type!="bell"&&o.type!="seal"&&o.type!="wizard"&&o.type!="return-rift"&&o.type!="exile-rift"&&o.type!="furnace-bell"&&o.type!="furnace-return")continue;
                if(o.type=="furnace-return"&&!State.flags.Contains(FurnaceWorld.Complete))continue;
                if(o.type=="seal"&&State.flags.Contains(BossEncounter.RoadFlag))continue;
                if(o.type=="exile-rift"&&!Boss.Defeated&&!State.flags.Contains(ExileStory.Exiled))continue;
                if(o.type=="chest"&&State.opened.Contains(o.id)||o.type=="key"&&State.inventory.Contains("dungeon-key"))continue;
                float d=Math.Abs(o.x-p.Center);if(d<closest&&Math.Abs(o.y-p.Feet)<75){closest=d;Near=o;}
            }
            if(input.interact&&Near!=null&&!dodgeStarted)Interact(Near);
        }
        public void Move(Body p,float dt,float oldX,float oldY,bool was,bool player)
        {
            bool follow=p.grounded&&p.vy>=0&&p.drop<=0;p.x+=p.vx*dt;
            if(follow)foreach(var s in Solids)
            {
                if(p.Center<s.x||p.Center>s.x+s.w||Math.Abs(s.Slope(p.Center))>Maths.Walkable)continue;
                float oldTop=s.Height(oldX+p.w/2);
                if(Math.Abs(oldY+p.h-oldTop)<=3&&Math.Abs(s.Height(p.Center)-oldTop)<=Math.Abs(p.x-oldX)*Maths.Walkable+2)
                {p.y=s.Height(p.Center)-p.h;break;}
            }
            foreach(var s in Solids)
            {
                if(s.oneWay||p.x+p.w<=s.x||p.x>=s.x+s.w)continue;
                float top=s.Height(p.Center);
                // The leading edge overlaps a neighbouring bank before the centre reaches it.
                // Treat small walkable seams as steps, while retaining real walls and steep faces.
                if(follow&&p.Feet>top&&p.Feet-top<=8&&Math.Abs(s.Slope(p.Center))<=Maths.Walkable)
                {
                    bool blocked=Solids.Exists(other=>other!=s&&!other.oneWay&&p.x+p.w>other.x&&p.x<other.x+other.w&&
                        top-p.h<other.y+other.h&&oldY>=other.y+other.h-.1f);
                    if(!blocked)p.y=top-p.h;
                }
                if(p.y<s.y+s.h&&p.Feet>top+.05f)
                {
                    if(s.surface!=null&&s.surface.Length>0)
                        p.x=oldX+p.w<=s.x?s.x-p.w:oldX>=s.x+s.w?s.x+s.w:oldX;
                    else if(p.vx!=0)p.x=p.vx>0?s.x-p.w:s.x+s.w;
                    p.vx=0;
                }
            }
            p.x=Maths.Clamp(p.x,20,World.width-p.w-20);p.y+=p.vy*dt;p.grounded=false;
            foreach(var s in Solids)
            {
                if(p.x+p.w<=s.x||p.x>=s.x+s.w)continue;
                float top=s.Height(p.Center),oldTop=s.Height(oldX+p.w/2);
                if(s.oneWay&&(p.drop>0||oldY+p.h>oldTop+3||p.vy<0))continue;
                float tolerance=14+Math.Abs(p.x-oldX)*Maths.Walkable;
                if(p.vy>=0&&p.Feet>=top&&oldY+p.h<=top+tolerance&&p.y<s.y+s.h)
                {
                    p.y=top-p.h;
                    if(!was&&p.vy>200){p.land=.24f;if(player)Emit("land");}
                    p.vy=0;p.grounded=Math.Abs(s.Slope(p.Center))<=Maths.Walkable;p.jumps=0;p.airDashed=false;
                }
                else if(p.vy<0&&!s.oneWay&&p.y<s.y+s.h&&oldY>=s.y+s.h-1){p.y=s.y+s.h;p.vy=0;}
            }
        }
        public void Interact(WorldObject o)
        {
            if(o==null||Story.Active||Dead)return;
            if(o.type=="wizard")Story.MeetWizard();
            if(o.type=="return-rift")Story.Return();
            if(o.type=="exile-rift"&&(Boss.Defeated||State.flags.Contains(ExileStory.Exiled)))Story.Arrive();
            if(o.type=="furnace-return"&&State.flags.Contains(FurnaceWorld.Complete))Story.Arrive();
            if(o.type=="furnace-bell")
            {
                if(!State.flags.Contains(FurnaceWorld.Complete)){State.flags.Add(FurnaceWorld.Complete);CollectWill(40);State.heals+=2;}
                Emit("read","The furnace bell answers. The passage beside the last flame now returns to Maerun. The cloister is yours to revisit.","THE FIRE REMEMBERS");
            }
            if(o.type=="flame")
            {
                if(Player.action!=null||!Player.grounded)return;
                Player.facing=o.x>=Player.Center?1:-1;Begin("rest");Player.action.name=o.name;Player.vx=0;State.checkpoint=o.id;
            }
            if(o.type=="inscription")Emit("inscription",o.text,o.title);
            if(o.type=="chest"&&!State.opened.Contains(o.id))
            {
                State.opened.Add(o.id);
                if(o.item=="healing-draught")State.heals+=Math.Max(1,o.count);
                else if(o.item=="will-ember")CollectWill(35);
                else
                {
                    if(!State.inventory.Contains(o.item))State.inventory.Add(o.item);
                    var item=Array.Find(World.items,i=>i.id==o.item);
                    if(item!=null&&((item.slot=="sword"&&string.IsNullOrEmpty(State.equipped.sword))||(item.slot=="armor"&&string.IsNullOrEmpty(State.equipped.armor))))Equip(o.item);
                }
                var loot=Array.Find(World.items,i=>i.id==o.item);Emit("read",loot==null?o.item:loot.description,loot==null?"Found":loot.name);
            }
            if(o.type=="key"&&!State.inventory.Contains("dungeon-key")){State.inventory.Add("dungeon-key");Emit("message","Dungeon Key · the Sunken Ossuary awaits");}
            if(o.type=="door")
            {
                if(State.flags.Contains("dungeon-open"))Emit("message","The way below stands open.");
                else if(State.inventory.Contains("dungeon-key")){State.flags.Add("dungeon-open");RefreshSolids();Emit("message","The ossuary opens. Something stirs far below.");}
                else Emit("message","Locked. Seek the bellkeeper’s key above the ruined tower.");
            }
            if(o.type=="lever")
            {if(!State.flags.Contains("shortcut-open"))State.flags.Add("shortcut-open");RefreshSolids();Emit("message","The return chain is lowered. W / S to climb.");}
            if(o.type=="bell"){if(!State.flags.Contains("bell-rung"))State.flags.Add("bell-rung");Emit("message","The bell remembers. The graveyard answers.");}
            if(o.type=="seal")
            {
                if(!State.flags.Contains(BossEncounter.RoadFlag)){State.flags.Add(BossEncounter.RoadFlag);RefreshSolids();Emit("message","The seal breaks. A flame waits beyond the gates.");}
                else Emit("message",Boss.Defeated?"The Gatekeeper has fallen. The deeper road awaits.":"Cross the inner arch to face the Gatekeeper.");
            }
            Emit("save");
        }
        public void Equip(string id)
        {
            var item=Array.Find(World.items,i=>i.id==id);if(item==null||!State.inventory.Contains(id))return;
            if(item.slot=="sword")State.equipped.sword=id;if(item.slot=="armor")State.equipped.armor=id;Emit("save");
        }
        public void Damage(int amount,int direction=0)
        {
            if(Dead||Story.Active||Boss.Transforming||Player.invulnerable>0)return;
            Player.action=null;Player.specialReady=false;Player.dash=0;Player.stagger=.5f;Player.hurtDirection=direction==0?-Player.facing:direction;
            Player.weave=0;Player.weaveAttack=null;EndFocus();State.health=Math.Max(0,State.health-amount);Player.invulnerable=.8f;Emit("hurt");
            if(State.health<=0)Die();
        }
        public void Die()
        {
            if(Dead||Story.Active)return;
            if(Story.TryBanish())return;
            Dead=true;DeathTime=0;State.health=0;State.deaths++;EndFocus();Near=null;
            Player.action=null;Player.specialReady=false;Player.vx=Player.vy=Player.knockback=Player.dash=0;Player.stagger=0;
            pending=new Controls();Emit("death");
            Boss.Abort();
        }
        public void CollectWill(int amount)
        {State.will=(int)Maths.Clamp(State.will+Math.Max(0,amount),0,100);Emit("will");Emit("save");}
        public void PrimeSpecial()
        {
            if(Dead||Player.specialReady||Player.stagger>0||string.IsNullOrEmpty(State.equipped.sword))return;
            if(State.will<SpecialCost){Emit("will-empty");return;}
            State.will-=SpecialCost;Player.specialReady=true;Emit("will-prime");Emit("save");
        }
        public void Heal()
        {
            if(State.heals<=0){Emit("message","No healing draughts. Rest at a flame.");return;}
            if(State.health>=100)return;State.heals--;State.health=Math.Min(100,State.health+45);Emit("message","Healing draught · health restored");Emit("save");
        }
        public void Respawn(bool died)
        {
            State.health=100;if(died)State.deaths++;Dead=false;DeathTime=0;Player=MakePlayer();Combat.Reset();Boss.Reset();RefreshSolids();Cape=new ClothSimulation();Near=null;pending=new Controls();EndFocus();Emit("save");Emit("respawn");
        }
    }
}
