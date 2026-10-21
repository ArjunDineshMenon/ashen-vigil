using System;
using System.IO;
using System.Web.Script.Serialization;
using AshenVigil.Core;

// Runs the actual Unity-independent simulation, without substituting Unity API stubs.
static class CoreChecks
{
    static WorldData world;
    static int passed;
    static void Assert(bool value,string message){if(!value)throw new Exception(message);}
    static void Check(string name,Action test){test();passed++;Console.WriteLine("PASS "+name);}
    static GameSimulation Fresh(){return new GameSimulation(world);}
    static void Tick(GameSimulation g,int count,Controls input)
    {for(int i=0;i<count;i++){g.Update(1f/60,input);g.Events.Clear();}}
    static void Interact(GameSimulation g,string id){g.Interact(Array.Find(world.objects,o=>o.id==id));}
    static void Go(GameSimulation g,float x,float floor)
    {
        var support=Array.Find(g.World.platforms,s=>s.y==floor&&x>=s.x&&x<=s.x+s.w);
        float target=support==null?floor:support.Height(x);
        for(int frame=0;frame<1800;frame++)
        {
            var p=g.Player;float dx=x-p.Center;
            if(Math.Abs(dx)<24&&Math.Abs(p.Feet-(support==null?floor:support.Height(p.Center)))<3&&p.grounded)return;
            bool thin=Array.Exists(g.World.platforms,s=>s.oneWay&&p.Center>=s.x&&p.Center<=s.x+s.w&&Math.Abs(p.Feet-s.Height(p.Center))<3);
            bool drop=p.grounded&&target>p.Feet+3&&Math.Abs(dx)<90&&thin;
            bool jump=drop||(p.grounded&&(Math.Abs(dx)>65||target<p.Feet-3))||(!p.grounded&&p.jumps==1&&p.vy>-35);
            float brake=p.vx*Math.Abs(p.vx)/(2*(p.grounded?2100:1350));
            g.Update(1f/60,new Controls{right=dx-brake>7,left=dx-brake< -7,jump=jump,down=drop,sprint=!p.grounded||Math.Abs(dx)>160});
            g.Events.Clear();
        }
        throw new Exception("Route stalled at "+g.Player.Center+", "+g.Player.Feet+" heading to "+x+", "+floor);
    }
    static void Route(GameSimulation g,float[,] points)
    {for(int i=0;i<points.GetLength(0);i++)Go(g,points[i,0],points[i,1]);}
    static int Main(string[] args)
    {
        try
        {
            world=new JavaScriptSerializer{MaxJsonLength=1000000}.Deserialize<WorldData>(File.ReadAllText(args[0]));
            Check("world data",()=>{Assert(world.regions.Length==8&&world.platforms.Length==48&&world.objects.Length==63&&world.encounters.Length==22,"Missing exported content");});
            Check("walk, sprint, brake, slope contact",()=>{
                var g=Fresh();Tick(g,50,new Controls{right=true});Assert(Math.Abs(g.Player.vx-105)<1,"Walk speed");
                Tick(g,30,new Controls{right=true,sprint=true});Assert(Math.Abs(g.Player.vx-445)<1,"Sprint speed");
                Tick(g,30,new Controls());Assert(Math.Abs(g.Player.vx)<1&&g.Player.grounded,"Brake");
                var s=Array.Find(world.platforms,v=>v.id=="spawn-ground");Assert(Math.Abs(g.Player.Feet-s.Height(g.Player.Center))<.1f,"Feet do not follow terrain");
            });
            Check("jump, double jump and air dash",()=>{
                var g=Fresh();g.Update(1f/60,new Controls{jump=true});Assert(g.Player.jumps==1&&g.Player.vy<0,"First jump");
                Tick(g,8,new Controls());g.Update(1f/60,new Controls{jump=true});Assert(g.Player.jumps==2&&g.Player.vy< -500,"Double jump");
                g.Update(1f/60,new Controls{dash=true,right=true});Assert(g.Player.airDashed&&g.Player.vx>700,"Air dash");
                Tick(g,120,new Controls());Assert(g.Player.grounded&&!g.Player.airDashed,"Landing reset");
            });
            Check("perfect dodge consumes one attack only",()=>{
                var g=Fresh();g.Begin("dodge");g.Player.action.time=.05f;
                Assert(g.Combat.Receive("a",20,1)=="evaded"&&g.State.health==100,"Perfect dodge window");
                Assert(g.Combat.Receive("a",20,1)=="evaded","Same attack continuation");
                Assert(g.Combat.Receive("b",20,1)=="hit"&&g.State.health==80,"Another attack must hurt");
                g=Fresh();g.Begin("dodge");g.Player.action.time=.2f;
                Assert(g.Combat.Receive("late",20,1)=="hit","Late dodge grants immunity");
            });
            Check("rest animation, checkpoint and save round trip",()=>{
                var g=Fresh();g.State.health=35;Interact(g,"spawn-flame");Assert(g.State.health==35&&g.Player.action.kind=="rest","Rest should bow before healing");
                Tick(g,45,new Controls());Assert(g.State.health==100&&g.State.checkpoint=="spawn-flame","Rest restoration");
                var json=new JavaScriptSerializer();var loaded=new GameSimulation(world,json.Deserialize<SaveData>(json.Serialize(g.State)));
                Assert(loaded.State.checkpoint=="spawn-flame"&&Math.Abs(loaded.Player.x-590)<1,"Checkpoint restore");
            });
            Check("sword active window and combo",()=>{
                var g=Fresh();Interact(g,"watchman-chest");g.Update(1f/60,new Controls{attack=true});
                Assert(g.Player.action.kind=="swing"&&!CombatSystem.Blade(g.Player).HasValue,"Windup");
                Tick(g,13,new Controls());Assert(CombatSystem.Blade(g.Player).HasValue,"Active blade");
                g.Update(1f/60,new Controls{attack=true});Tick(g,23,new Controls());Assert(g.Player.action!=null&&g.Player.action.combo==1,"Queued return stroke");
            });
            Check("cape constraints remain finite during movement",()=>{
                var g=Fresh();Tick(g,120,new Controls{right=true,sprint=true});Tick(g,40,new Controls{left=true});
                for(int i=1;i<g.Cape.Nodes.Length;i++){var a=g.Cape.Nodes[i-1];var b=g.Cape.Nodes[i];float d=Maths.Distance(a.x-b.x,a.y-b.y);Assert(!float.IsNaN(d)&&d<=5.21f*g.Player.h/54,"Cape stretch");}
            });
            Check("spawn to seal traversal with encounters disabled",()=>{
                var g=Fresh();g.Combat.Enemies.Clear();Go(g,590,640);Interact(g,"spawn-flame");Go(g,2235,640);Interact(g,"watchman-chest");
                Route(g,new float[,]{{2940,640},{3240,620},{3610,570},{4000,510},{4450,560},{4880,480},{5380,550},{5830,640},{6200,640}});
                Interact(g,"grounds-flame");Go(g,8170,640);Interact(g,"dungeon-door");Assert(!g.State.flags.Contains("dungeon-open"),"Door opens without key");
                Route(g,new float[,]{{7100,510},{7400,385},{7620,265},{8070,185}});Interact(g,"dungeon-key");Go(g,8170,185);Tick(g,145,new Controls{down=true});Go(g,8200,640);Interact(g,"dungeon-door");
                Route(g,new float[,]{{8500,665},{8870,795},{9240,925},{9600,1055},{10060,1185},{10390,1200},{10800,1260},{11310,1300},{11720,1380},{12400,1420},{13250,1460}});
                Interact(g,"vigil-flame");Go(g,17530,1460);Interact(g,"sealed-road");Assert(g.State.flags.Contains(BossEncounter.RoadFlag)&&!g.State.finished&&g.State.deaths==0&&g.State.visited.Count==8,"Incomplete traversal");
                Go(g,17810,1460);g.Interact(Array.Find(g.World.objects,o=>o.id=="keeper-flame"));Tick(g,160,new Controls());
                Assert(g.State.checkpoint=="keeper-flame"&&!g.Boss.Active,"Threshold checkpoint did not remain safe");Go(g,18110,1460);Assert(g.Boss.Active,"Route did not enter boss chamber");
            });
            Check("optional sword and lower recovery route",()=>{
                var g=Fresh();g.Combat.Enemies.Clear();Route(g,new float[,]{{2950,640},{3240,620},{3380,430},{3670,295},{4250,180}});Interact(g,"pilgrim-sword-chest");Assert(g.State.inventory.Contains("pilgrim-sword"),"Optional sword");
                g.Player=new Body{x=4180};g.Player.y=850-g.Player.h;Route(g,new float[,]{{5390,850},{5590,750},{5830,640}});Assert(g.State.deaths==0,"Recovery exit");
            });
            Check("walk across terrain joins in both directions without stopping",()=>{
                foreach(float seam in new[]{1550f,2750f,6000f,13800f})foreach(int dir in new[]{-1,1})
                {
                    var g=Fresh();g.Combat.Enemies.Clear();g.Player.x=seam-dir*75;
                    var s=Array.Find(world.platforms,v=>g.Player.Center>=v.x&&g.Player.Center<v.x+v.w&&v.y==(seam==13800?1460:640));
                    g.Player.y=s.Height(g.Player.Center)-g.Player.h;
                    Tick(g,130,new Controls{right=dir>0,left=dir<0});
                    Assert((g.Player.Center-seam)*dir>100,"Caught at terrain seam "+seam+" direction "+dir);
                }
            });
            Check("inscriptions never stop movement or open a blocking read event",()=>{
                var g=Fresh();g.Player.x=800;var s=Array.Find(world.platforms,v=>v.id=="spawn-ground");g.Player.y=s.Height(g.Player.Center)-g.Player.h;
                Tick(g,15,new Controls{right=true});g.Events.Clear();Interact(g,"spawn-inscription");
                Assert(g.Events.Exists(e=>e.type=="inscription")&&!g.Events.Exists(e=>e.type=="read")&&g.Player.action==null,"Blocking inscription");
                float start=g.Player.x;Tick(g,60,new Controls{right=true});Assert(g.Player.x>start+100,"Inscription stopped movement");
            });
            Check("perfect dodge slows simulation briefly in real time",()=>{
                var g=Fresh();g.Begin("dodge");g.Player.action.time=.05f;g.Combat.Receive("weave",20,1);float before=g.Time;
                g.Update(.05f,new Controls());Assert(g.Time-before<.025f&&g.SimulationRate<1,"Focus did not slow time");
                Tick(g,65,new Controls());Assert(g.FocusRemaining==0&&g.SimulationRate==1&&g.Player.invulnerable==0,"Focus did not expire with the roll");
                g.PerfectFocus();g.Respawn(false);Assert(g.FocusRemaining==0,"Respawn retained slow motion");
            });
            Check("runners pursue, remember and respect sanctuaries",()=>{
                var g=Fresh();var z=g.Combat.Enemies[0];g.Combat.Enemies.RemoveAll(e=>e!=z);
                g.Player.x=2880;g.Player.y=640-g.Player.h;g.Player.invulnerable=10;
                float start=z.x;Tick(g,40,new Controls());Assert(z.x>start+90&&z.memory>0,"Enemy did not run and acquire player");
                g.Player.x=4200;g.Player.y=510-g.Player.h;g.Update(1f/60,new Controls());Assert(z.memory>0,"Enemy forgot instantly");
                g.Player.x=2100;g.Player.y=640-g.Player.h;g.Update(1f/60,new Controls());Assert(z.attack==null&&z.memory==0,"Sanctuary did not disengage");
            });
            Check("enemy attacks track preparation but commit before contact",()=>{
                var g=Fresh();var z=g.Combat.Enemies[0];g.Combat.Enemies.RemoveAll(e=>e!=z);
                g.Solids.Clear();g.Solids.Add(new Surface{x=4800,y=640,w=700,h=500});
                z.x=z.home=5000;z.y=640-z.h;z.facing=1;
                g.Player.x=4940;g.Player.y=640-g.Player.h;g.Player.invulnerable=10;
                var move=Array.Find(world.moves,m=>m.id=="cleave");
                z.attack=new EnemyAttack{id="commit",move=move,time=.1f,facing=1};
                Tick(g,1,new Controls());Assert(z.attack.facing==-1,"Preparation failed to track behind");
                z.attack.time=move.windup-.10f;g.Player.x=5110;
                Tick(g,1,new Controls());Assert(z.attack.facing==-1,"Attack turned during its committed telegraph");
            });
            Check("runner clears a reachable gap and lands on the higher ledge",()=>{
                var g=Fresh();var z=g.Combat.Enemies[0];g.Combat.Enemies.RemoveAll(e=>e!=z);
                g.Solids.Clear();g.Solids.Add(new Surface{x=4900,y=640,w=200,h=500});g.Solids.Add(new Surface{x=5180,y=600,w=300,h=500});
                z.x=z.home=5040;z.y=640-z.h;z.grounded=true;
                g.Player.x=5330;g.Player.y=600-g.Player.h;g.Player.invulnerable=10;
                bool airborne=false,landed=false;
                for(int f=0;f<110;f++){Tick(g,1,new Controls());airborne|=!z.grounded;landed|=z.Center>5180&&z.grounded&&Math.Abs(z.Feet-600)<1;}
                Assert(airborne&&landed&&!z.dead,"Runner failed reachable ledge pursuit");
            });
            Check("runner stops at an unreachable drop",()=>{
                var g=Fresh();var z=g.Combat.Enemies[0];g.Combat.Enemies.RemoveAll(e=>e!=z);
                g.Solids.Clear();g.Solids.Add(new Surface{x=4900,y=640,w=200,h=500});g.Solids.Add(new Surface{x=5650,y=640,w=400,h=500});
                z.x=z.home=5020;z.y=640-z.h;z.grounded=true;
                g.Player.x=5750;g.Player.y=640-g.Player.h;g.Player.invulnerable=10;
                Tick(g,120,new Controls());Assert(z.Center<5100&&z.grounded,"Runner fell into unreachable gap");
            });
            Check("dodge immediately cancels attack, rest, recovery and stagger",()=>{
                foreach(string kind in new[]{"swing","rest","stagger","recovery"})
                {
                    var g=Fresh();g.Combat.Enemies.Clear();g.Player.actionCooldown=.4f;
                    if(kind=="swing"||kind=="rest")g.Begin(kind);else if(kind=="stagger")g.Damage(10);
                    g.Update(1f/120,new Controls{dash=true,right=true,attack=true});
                    Assert(g.Player.action!=null&&g.Player.action.kind=="dodge"&&g.Player.vx>400&&g.Player.stagger==0,"Dodge failed to interrupt "+kind);
                    Assert(!g.Events.Exists(e=>e.type=="sword-swing"),"Cancelled strike still fired");
                }
            });
            Check("damage produces half-second stagger and visible recoil displacement",()=>{
                var g=Fresh();g.Combat.Enemies.Clear();Interact(g,"watchman-chest");float x=g.Player.x;
                g.Combat.Receive("impact",20,1);Assert(g.Player.stagger==.5f,"Wrong stagger duration");
                Tick(g,12,new Controls{left=true,attack=true,jump=true});
                Assert(g.Player.x>x+5&&g.Player.stagger>.25f&&g.Player.action==null&&g.Player.grounded,"Stagger did not recoil or accepted attack/jump");
                Tick(g,19,new Controls());g.Update(1f/60,new Controls{attack=true});
                Assert(g.Player.stagger==0&&g.Player.action!=null&&g.Player.action.kind=="swing","Control did not return after stagger");
            });
            Check("perfect dodge keeps rolling and rolls under high attacks",()=>{
                var g=Fresh();g.Begin("dodge");g.Player.action.time=.08f;g.Combat.Receive("perfect",20,1);
                var pose=BodyPose.Traveler(g.Player,g.Time);Assert(pose.roll>.1f&&g.FocusRemaining>0,"Perfect dodge replaced roll with upright weave");
                var high=new Strike{x=g.Player.x-30,y=g.Player.y+4,ex=g.Player.x+80,ey=g.Player.y+4,pad=1};
                Assert(!CombatSystem.Hits(high,g.Player),"Rolling hurtbox is still standing height");
                g.Player.action=null;Assert(CombatSystem.Hits(high,g.Player),"Standing hurtbox incorrect");
            });
            Check("three-cut chain, directional cuts and aerial attack",()=>{
                var g=Fresh();g.Combat.Enemies.Clear();Interact(g,"watchman-chest");
                g.Update(1f/60,new Controls{attack=true});Tick(g,9,new Controls());g.Update(1f/60,new Controls{attack=true});
                while(g.Player.action.combo==0)Tick(g,1,new Controls());
                Tick(g,9,new Controls());g.Update(1f/60,new Controls{attack=true});
                while(g.Player.action.combo==1)Tick(g,1,new Controls());
                Assert(g.Player.action.combo==2&&g.Player.action.move==2,"Third cut missing");
                foreach(int kind in new[]{3,4,5})
                {
                    g=Fresh();g.Combat.Enemies.Clear();Interact(g,"watchman-chest");if(kind==5){g.Player.grounded=false;g.Player.y-=100;}
                    g.Update(1f/60,new Controls{attack=true,up=kind==3,down=kind==4});Assert(g.Player.action.move==kind,"Directional or air cut missing");
                    var move=SwordMotion.Get(g.Player.action);g.Player.action.time=move.windup+move.active*.5f;
                    var strike=CombatSystem.Blade(g.Player);Assert(strike.HasValue,"Active move has no collision");
                    Assert(Math.Abs(Maths.Distance(strike.Value.ex-strike.Value.x,strike.Value.ey-strike.Value.y)-move.reach)<.01f,"Blade and move reach differ");
                }
            });
            Check("three distinct buffered combo families retain their chosen style",()=>{
                foreach(int family in new[]{0,1,2})
                {
                    var g=Fresh();g.Combat.Enemies.Clear();Interact(g,"watchman-chest");
                    g.Update(1f/60,new Controls{attack=true,up=family==1,down=family==2});
                    var seen=new System.Collections.Generic.HashSet<int>();
                    for(int f=0;f<360;f++)
                    {
                        var a=g.Player.action;if(a==null)break;seen.Add(a.move);
                        Assert(a.family==family&&a.move==SwordMotion.ChainMove(family,a.combo),"Combo changed family");
                        g.Update(1f/120,new Controls{attack=f%12==0,up=family!=1,down=family!=2});
                        if(g.Player.action!=null&&g.Player.action.combo!=a.combo)
                            Assert(Math.Abs(g.Player.action.entryAngle-SwordMotion.Angle(a))<.001f,"Chained sword teleported between strokes");
                    }
                    Assert(seen.Count==3,"Spam did not reach all three moves for family "+family);
                }
            });
            Check("sky combos reach airborne targets and low combos stay at leg height",()=>{
                foreach(int family in new[]{1,2})
                {
                    var p=new Body{x=5000,y=640-74};bool skyHit=false,legHit=false;
                    var flying=new Body{x=p.Center+45,y=p.Feet-155,w=35,h=45};
                    var legs=new Body{x=p.Center+55,y=p.Feet-25,w=35,h=25};
                    for(int c=0;c<3;c++)
                    {
                        p.action=new ActionState{kind="swing",facing=1,move=SwordMotion.ChainMove(family,c),family=family};var m=SwordMotion.Get(p.action);
                        for(int sample=0;sample<30;sample++){p.action.time=m.windup+m.active*(sample+.5f)/30;var blade=CombatSystem.Blade(p).Value;skyHit|=CombatSystem.Hits(blade,flying);legHit|=CombatSystem.Hits(blade,legs);}
                    }
                    Assert(family==1?skyHit&&!legHit:legHit&&!skyHit,"Combo does not match its target height");
                }
            });
            Check("hollow and cleaver execute distinct predictable sequences with tuned damage",()=>{
                foreach(string type in new[]{"fist","axe"})
                {
                    var g=Fresh();var z=g.Combat.Enemies[0];g.Combat.Enemies.RemoveAll(e=>e!=z);z.type=type;
                    g.Solids.Clear();g.Solids.Add(new Surface{x=4800,y=640,w=1000,h=500});
                    z.x=z.home=5000;z.y=640-z.h;z.facing=1;z.cooldown=0;
                    g.Player.x=5070;g.Player.y=640-g.Player.h;g.Player.invulnerable=60;
                    var seen=new System.Collections.Generic.HashSet<string>();
                    for(int f=0;f<400;f++){Tick(g,1,new Controls());if(z.attack!=null)seen.Add(z.attack.move.id);}
                    for(int step=0;step<CombatSystem.SequenceLength(type);step++)
                    {
                        string id=CombatSystem.SequenceMove(type,step);Assert(seen.Contains(id),"Missing enemy sequence move "+id);
                        var move=Array.Find(world.moves,m=>m.id==id);Assert(move.damage==(type=="axe"?25:8),"Wrong enemy damage");
                        if(type=="axe")Assert(move.windup>=.95f&&move.recovery>=.95f,"Heavy attack lacks telegraph/recovery");
                    }
                    Assert(z.h>=94,"Zombie height not increased");
                }
            });
            Check("enemy evaporation grants Will once, caps mana and survives save loading",()=>{
                var g=Fresh();Interact(g,"watchman-chest");var z=g.Combat.Enemies[0];g.Combat.Enemies.RemoveAll(e=>e!=z);
                g.Solids.Clear();g.Solids.Add(new Surface{x=4800,y=640,w=700,h=500});g.Player.x=5000;g.Player.y=640-g.Player.h;
                z.x=5050;z.y=640-z.h;z.health=1;g.Begin("swing");g.Player.action.time=.24f;
                g.Combat.Update(1f/120);Assert(z.dead&&g.State.will==0,"Kill/reward timing incorrect");
                Tick(g,80,new Controls());int reward=z.type=="axe"?25:z.type=="bow"?15:12;
                Assert(g.State.will==reward&&z.willReleased,"Evaporated enemy did not grant Will");
                Tick(g,120,new Controls());Assert(g.State.will==reward,"Duplicate Will reward");
                g.CollectWill(200);Assert(g.State.will==100,"Mana exceeded maximum");
                var json=new JavaScriptSerializer();var loaded=new GameSimulation(world,json.Deserialize<SaveData>(json.Serialize(g.State)));
                Assert(loaded.State.will==100,"Will was not saved");
            });
            Check("death locks input, shows one-second blackout and respawns at last flame",()=>{
                var g=Fresh();g.Combat.Enemies.Clear();Interact(g,"spawn-flame");Tick(g,150,new Controls());
                g.Player.x=2600;g.State.will=37;var old=g.Player;g.Combat.Receive("fatal",100,1);g.Die();
                Assert(g.Dead&&g.State.health==0&&g.State.deaths==1&&old.vx==0,"Death state/count wrong");
                Tick(g,120,new Controls{attack=true,dash=true,right=true,jump=true,heal=true});
                Assert(g.Dead&&g.Player==old&&g.Player.x==2600&&g.Player.action==null,"Death accepted input or respawned too early");
                Assert(g.DeathTime>=GameSimulation.DeathReveal&&g.DeathTime<GameSimulation.DeathReveal+GameSimulation.DeathBlackout,"Blackout missing");
                Tick(g,49,new Controls());Assert(!g.Dead&&g.State.health==100&&Math.Abs(g.Player.x-590)<1&&g.State.will==37,"Checkpoint respawn wrong");
                g.Player.y=world.height+10;Tick(g,1,new Controls());Assert(g.Dead&&g.State.deaths==2,"Falling bypassed death flow");
            });
            Check("ground combo ends in one physical jump and landing, cancellable by dodge",()=>{
                var g=Fresh();g.Combat.Enemies.Clear();Interact(g,"watchman-chest");
                g.Solids.Clear();g.Solids.Add(new Surface{x=4800,y=640,w=1200,h=500});g.Player.x=5000;g.Player.y=640-g.Player.h;
                bool airborne=false,landed=false,descendingStrike=false;int jumps=0;float highest=640;
                for(int f=0;f<180;f++)
                {
                    g.Update(1f/60,new Controls{attack=f%7==0});
                    foreach(var e in g.Events)if(e.type=="jump")jumps++;g.Events.Clear();
                    var a=g.Player.action;if(a!=null&&a.move==2)
                    {airborne|=!g.Player.grounded;highest=Math.Min(highest,g.Player.Feet);landed|=airborne&&g.Player.grounded;descendingStrike|=g.Player.vy>0&&SwordMotion.Active(a);}
                    if(landed&&g.Player.action==null)break;
                }
                Assert(jumps==1&&airborne&&landed&&highest<610&&descendingStrike,"Finisher is not one real jumping downstroke");
                g.Begin("swing",2);Tick(g,13,new Controls());Assert(!g.Player.grounded,"Finisher failed to launch");
                g.Update(1f/120,new Controls{dash=true});Assert(g.Player.action==null&&g.Player.dash>0,"Dodge could not cancel jumping finisher");
            });
            Check("V reserves exactly 50 Will and empowers only the next attack",()=>{
                var g=Fresh();g.Combat.Enemies.Clear();Interact(g,"watchman-chest");g.State.will=100;
                g.Update(1f/120,new Controls{special=true});Assert(g.State.will==50&&g.Player.specialReady,"Prime failed");
                g.Update(1f/120,new Controls{special=true});Assert(g.State.will==50,"Repeated prime charged twice");
                g.Update(1f/120,new Controls{attack=true});Assert(g.Player.action.empowered&&!g.Player.specialReady,"Primed charge not transferred");
                Tick(g,8,new Controls());g.Update(1f/120,new Controls{attack=true});
                for(int f=0;f<100&&g.Player.action.combo==0;f++)Tick(g,1,new Controls());
                Assert(g.Player.action.combo==1&&!g.Player.action.empowered,"Charge leaked into next combo strike");
                g.State.will=49;g.PrimeSpecial();Assert(!g.Player.specialReady&&g.State.will==49,"Insufficient Will was accepted");
                g.State.will=50;g.PrimeSpecial();Assert(!g.Player.action.empowered&&g.Player.specialReady,"V changed an already running attack");
                g.Damage(8);Assert(!g.Player.specialReady,"Stagger retained a primed charge");
                g.State.will=50;g.Player.stagger=0;g.PrimeSpecial();g.Die();Assert(!g.Player.specialReady,"Death retained a primed charge");
            });
            Check("empowered blade deals exactly four times normal damage and hits once per target",()=>{
                for(int move=0;move<SwordMotion.Moves.Length;move++)
                {
                    int normal=MeasureSwordDamage(move,false),special=MeasureSwordDamage(move,true);
                    Assert(normal>0&&special==normal*4,"Incorrect 4x multiplier on move "+move);
                }
            });
            Check("boss chamber copies exported data, seal gates access and locks only on entry",()=>{
                var g=Fresh();Assert(world.width==17880&&world.platforms.Length==48,"Boss extension mutated exported world");
                Assert(g.Solids.Exists(s=>s.id=="sealed-road-wall")&&!g.Boss.Active,"Seal missing before entry");
                Interact(g,"sealed-road");Assert(!g.Solids.Exists(s=>s.id=="sealed-road-wall"),"Seal did not open");
                g.Player.x=BossEncounter.Trigger;g.Player.y=BossEncounter.Floor-g.Player.h;Tick(g,1,new Controls());
                Assert(g.Boss.Active&&g.Solids.Exists(s=>s.id=="keeper-arena-lock"),"Arena lock missing");
                Tick(g,90,new Controls{left=true,sprint=true});Assert(g.Player.x>=BossEncounter.Left+40,"Knight escaped through arena lock");
            });
            Check("campaign road walks into boss room without interaction or a new player",()=>{
                var g=new GameSimulation(world,new SaveData{checkpoint="vigil-flame",heals=4,will=65});g.Combat.Enemies.Clear();
                g.State.inventory.Add("pilgrim-sword");g.State.equipped.sword="pilgrim-sword";var player=g.Player;
                for(int i=0;i<1500&&g.Player.Center<17800;i++)g.Update(1f/60,new Controls{right=true,sprint=true});
                Assert(g.Player.Center>=17800&&g.State.flags.Contains(BossEncounter.RoadFlag)&&!g.Boss.Active,"Campaign door blocked the approach or started combat before arch");
                Assert(object.ReferenceEquals(player,g.Player)&&g.State.will==65&&g.State.heals==4&&g.State.equipped.sword=="pilgrim-sword","Crossing replaced campaign character or resources");
                Tick(g,20,new Controls());g.Interact(Array.Find(g.World.objects,o=>o.id=="keeper-flame"));Tick(g,160,new Controls());
                Assert(g.State.checkpoint=="keeper-flame","Threshold rest was inaccessible");
                for(int i=0;i<120&&!g.Boss.Active;i++)g.Update(1f/60,new Controls{right=true,sprint=true});
                Assert(g.Boss.Active&&g.Solids.Exists(s=>s.id=="keeper-arena-lock")&&g.State.deaths==0,"Continuous campaign route did not start encounter");
                var json=new JavaScriptSerializer();var loaded=new GameSimulation(world,json.Deserialize<SaveData>(json.Serialize(g.State)));
                Assert(loaded.State.flags.Contains(BossEncounter.RoadFlag)&&!loaded.Solids.Exists(s=>s.id=="sealed-road-wall")&&!loaded.Boss.Active,"Reload reclosed campaign passage");
            });
            Check("all five randomized boss spells commit targets and retain recovery windows",()=>{
                var g=BossFight();var seen=new System.Collections.Generic.HashSet<BossSpell>();
                for(int frame=0;frame<4000;frame++)
                {
                    g.Update(1f/60,new Controls());
                    if(g.Boss.Casting&&g.Boss.Clock<.1f&&g.Boss.Spell!=BossSpell.Repulse)seen.Add(g.Boss.Spell);
                }
                Assert(seen.Count==5,"Boss did not execute all five spell patterns");
                for(int spell=0;spell<5;spell++)
                {
                    g=BossFight();BossAt(g,(BossSpell)spell,.01f);BossAt(g,(BossSpell)spell,g.Boss.Windup-.05f);
                    float target=g.Boss.TargetX;g.Player.x+=350;g.Boss.Update(.04f);
                    Assert(Math.Abs(g.Boss.TargetX-target)<.01f,"Boss retargeted after commitment: "+spell);
                    Assert(!g.Boss.Attacking,"Spell started before its windup");
                    BossAt(g,(BossSpell)spell,g.Boss.Windup+g.Boss.Duration+.1f);
                    Assert(g.Boss.Recovering&&!g.Boss.Attacking,"Missing punish window: "+spell);
                }
            });
            Check("boss projectiles and eruptions deal correct damage once with swept collision",()=>{
                foreach(var kind in new[]{HazardKind.Bolt,HazardKind.Bone,HazardKind.Ember})
                {
                    var g=BossFight();var spell=kind==HazardKind.Bolt?BossSpell.CursedBolts:kind==HazardKind.Bone?BossSpell.BoneEruption:BossSpell.FallingEmbers;
                    BossAt(g,spell,.80f);var h=Array.Find(g.Boss.Hazards,v=>v.alive&&!v.spent&&v.kind==kind);Assert(h!=null,"Missing hazard "+kind);
                    h.age=h.delay;g.Player.x=h.x-g.Player.w/2;g.Player.y=kind==HazardKind.Bone?BossEncounter.Floor-g.Player.h:h.y-g.Player.h/2;g.Player.invulnerable=0;
                    g.Boss.Update(1f/120);Assert(g.State.health==100-h.damage&&h.spent,"Wrong contact damage for "+kind);
                    int hp=g.State.health;g.Boss.Update(1f/120);Assert(g.State.health==hp,"Hazard hit twice");
                }
            });
            Check("bone attacks release after body preparation and leave traversable gaps",()=>{
                var g=BossFight();BossAt(g,BossSpell.BoneEruption,.65f);
                Assert(!Array.Exists(g.Boss.Hazards,v=>v.alive&&v.kind==HazardKind.Bone),"Bones appeared before attack release");
                BossAt(g,BossSpell.BoneEruption,.74f);var h=Array.Find(g.Boss.Hazards,v=>v.alive&&v.kind==HazardKind.Bone);g.Player.y=BossEncounter.Floor-g.Player.h;g.Player.invulnerable=0;
                g.Player.x=h.x+65;foreach(var hazard in g.Boss.Hazards)if(hazard.alive)hazard.age=hazard.delay;
                g.Boss.Update(.02f);Assert(g.State.health==100,"Gap between eruptions is not safe");
            });
            Check("tentacle sweep can be jumped or perfectly rolled and consumes its contact",()=>{
                var g=BossFight();BossAt(g,BossSpell.TentacleSweep,.97f);
                g.Player.x=g.Boss.Body.Center+g.Boss.Body.facing*180-g.Player.w/2;g.Player.y=BossEncounter.Floor-150;g.Player.invulnerable=0;
                g.Boss.Update(.01f);Assert(g.State.health==100,"Sweep hit above its reach");
                g.Player.y=BossEncounter.Floor-g.Player.h;g.Begin("dodge");g.Player.action.time=.05f;
                g.Boss.Update(.01f);Assert(g.State.health==100&&g.Player.action.perfectUsed&&g.FocusRemaining>0,"Perfect roll failed against sweep");
                g.Player.action=null;g.Player.weave=0;g.Boss.Update(.01f);Assert(g.State.health==100,"One sweep contacted twice");
            });
            Check("hunger pulls inward but bursts only near the boss",()=>{
                var g=BossFight();BossAt(g,BossSpell.HungerRitual,1.2f);g.Player.x=g.Boss.Body.Center-350;g.Player.invulnerable=0;
                g.Boss.Update(.02f);Assert(g.Player.knockback>0&&g.State.health==100,"Ritual pull direction or damage incorrect");
                BossAt(g,BossSpell.HungerRitual,2.3f);g.Player.x=g.Boss.Body.Center+30;g.Player.y=BossEncounter.Floor-g.Player.h;g.Player.invulnerable=0;
                g.Boss.Update(.10f);Assert(g.State.health==68,"Close ritual burst missing");
            });
            Check("boss damage uses actual sword hit windows and exact one-strike empowerment",()=>{
                var g=BossFight();g.State.equipped.sword="rusted-sword";g.Player.x=g.Boss.Body.x-45;g.Player.facing=1;
                g.Begin("swing");g.Player.action.time=.05f;g.Boss.Update(.001f);Assert(g.Boss.Health==BossEncounter.MaxHealth,"Windup damaged boss");
                g.Player.action.time=.30f;g.Boss.Update(.001f);int damage=BossEncounter.MaxHealth-g.Boss.Health;Assert(damage==34,"Sword missed boss hurt volume");
                g.Boss.Update(.001f);Assert(g.Boss.Health==BossEncounter.MaxHealth-damage,"Repeated sword damage");
                g.State.will=50;g.PrimeSpecial();g.Begin("swing");g.Player.action.time=.30f;g.Boss.Update(.001f);
                Assert(g.Boss.Health==BossEncounter.MaxHealth-damage*5,"Boss empowerment is not exactly 4x");
            });
            Check("boss death opens arena, awards once and survives save reload",()=>{
                var g=BossFight();g.State.inventory.Add("rusted-sword");g.State.equipped.sword="rusted-sword";
                for(int i=0;i<110&&!g.Boss.Defeated;i++)
                {if(g.Boss.Transforming)g.Boss.Update(4.6f);g.Player.x=g.Boss.Body.x-45;g.Player.facing=1;g.Begin("swing");g.Player.action.time=.30f;g.Boss.Update(.001f);}
                Assert(g.Boss.Defeated&&!g.Boss.Active&&g.State.finished,"Encounter never completed");
                Assert(g.State.will==60&&g.State.heals==2&&!g.Solids.Exists(s=>s.id=="keeper-arena-lock"),"Victory reward/lock");
                Assert(!Array.Exists(g.Boss.Hazards,h=>h.alive),"Victory retained hazards");g.Boss.Update(5);
                Assert(g.State.will==60&&g.State.heals==2,"Duplicate victory reward");
                g.State.checkpoint="keeper-flame";var json=new JavaScriptSerializer();var loaded=new GameSimulation(world,json.Deserialize<SaveData>(json.Serialize(g.State)));
                Assert(loaded.Boss.Defeated&&!loaded.Boss.Active&&loaded.State.checkpoint=="keeper-flame"&&loaded.State.finished,"Victory/checkpoint lost on load");
                loaded.Respawn(false);Assert(loaded.Boss.Defeated,"Rest/respawn resurrected defeated boss");
            });
            Check("death and active-fight reload reset boss and preserve a safe checkpoint",()=>{
                var g=BossFight();g.State.checkpoint="keeper-flame";BossAt(g,BossSpell.CursedBolts,1f);g.Die();
                Assert(!g.Boss.Active&&!Array.Exists(g.Boss.Hazards,h=>h.alive)&&!g.Solids.Exists(s=>s.id=="keeper-arena-lock"),"Death retained encounter hazards or gate");
                Tick(g,180,new Controls());Assert(!g.Dead&&!g.Boss.Active&&g.Boss.Health==BossEncounter.MaxHealth&&g.Player.Center<BossEncounter.Trigger,"Respawn not safe");
                g.Player.x=BossEncounter.Trigger;Tick(g,1,new Controls());Assert(g.Boss.Active,"Retry did not start");
                var json=new JavaScriptSerializer();var loaded=new GameSimulation(world,json.Deserialize<SaveData>(json.Serialize(g.State)));
                Assert(!loaded.Boss.Active&&loaded.Boss.Health==BossEncounter.MaxHealth&&loaded.Player.Center<BossEncounter.Trigger,"Reload resumed an unsafe battle");
            });
            Check("half-health transformation locks combat, clears spells and resumes once",()=>{
                var g=BossFight();g.Boss.Body.vx=110;TriggerTransformation(g);int hp=g.Boss.Health,will=g.State.will;float x=g.Player.x,y=g.Player.y,bossX=g.Boss.Body.x;
                Assert(hp==BossEncounter.MaxHealth/2&&g.Boss.Active&&!g.Boss.Enraged,"Half-health transition missing");
                Assert(!Array.Exists(g.Boss.Hazards,h=>h.alive),"Transformation retained spells");
                Tick(g,90,new Controls{right=true,jump=true,attack=true,dash=true,special=true,heal=true});g.Player.invulnerable=0;g.Damage(50);
                Assert(g.Player.x==x&&g.Player.y==y&&g.Player.action==null&&g.State.health==100&&g.State.will==will,"Cutscene accepted gameplay or damage");
                Assert(g.Boss.Body.x==bossX&&g.Boss.Body.vx==0,"Grounded boss drifted during mana gathering");
                Tick(g,190,new Controls());Assert(!g.Boss.Transforming&&g.Boss.Enraged&&g.Boss.Health==hp&&g.Boss.Body.h==420,"Enraged handoff failed");
                g.Player.x=g.Boss.Body.x-45;g.Player.y=g.Boss.Body.Feet-g.Player.h;g.Player.facing=1;g.Begin("swing");g.Player.action.time=.3f;g.Boss.Update(.001f);
                Assert(!g.Boss.Transforming&&g.Boss.Health<hp,"Half-health transition replayed");
            });
            Check("transformation skip uses the same handoff and dying resets phase",()=>{
                var g=BossFight();TriggerTransformation(g);g.Update(1f/120,new Controls{skip=true});Assert(g.Boss.Transforming,"Early skip bypassed transition setup");
                Tick(g,35,new Controls());g.Update(1f/120,new Controls{skip=true,attack=true});
                Assert(g.Boss.Enraged&&!g.Boss.Transforming&&g.Player.action==null,"Skip retained attack input");
                g.State.checkpoint="keeper-flame";g.Die();Tick(g,180,new Controls());
                Assert(!g.Boss.Enraged&&!g.Boss.Transforming&&g.Boss.Health==BossEncounter.MaxHealth&&g.Boss.Body.h==350,"Retry retained enraged state");
            });
            Check("boss jumps have gravity, arena bounds and a landing shockwave",()=>{
                var g=BossFight();bool airborne=false,descending=false,landed=false;float highest=BossEncounter.Floor;
                for(int i=0;i<6000&&!landed;i++)
                {
                    g.Update(1f/120,new Controls());highest=Math.Min(highest,g.Boss.Body.Feet);
                    if(g.Boss.Jumping){airborne=true;descending|=g.Boss.Body.vy>0;}
                    if(airborne&&!g.Boss.Jumping&&g.Boss.Body.grounded)landed=true;
                    Assert(g.Boss.Body.x>=BossEncounter.Left&&g.Boss.Body.x+g.Boss.Body.w<=BossEncounter.Right,"Boss jumped outside arena");
                }
                Assert(airborne&&descending&&landed&&highest<BossEncounter.Floor-100,"Boss did not complete a physical leap");
                Assert(Array.Exists(g.Boss.Hazards,h=>h.alive&&h.kind==HazardKind.Shockwave),"Landing has no shockwave");
            });
            Check("lingering near boss triggers a large tentacle knockback",()=>{
                var g=BossFight();BossAt(g,BossSpell.CursedBolts,.01f);bool repulse=false;
                for(int i=0;i<400;i++)
                {
                    g.Player.x=g.Boss.Body.Center+65;g.Player.y=g.Boss.Body.Feet-g.Player.h;g.Player.invulnerable=1000;
                    g.Update(1f/120,new Controls());
                    if(g.Boss.Casting&&g.Boss.Spell==BossSpell.Repulse){repulse=true;break;}
                }
                Assert(repulse,"Close pressure did not trigger tentacles");float start=g.Player.x;g.Player.invulnerable=0;
                Tick(g,25,new Controls());Assert(Math.Abs(g.Player.vx)>650&&g.Player.vy<0,"Repulse did not launch knight");
                Tick(g,30,new Controls());Assert(Math.Abs(g.Player.x-start)>300,"Repulse displacement too small");
            });
            Check("meteor shower spans the arena with large accelerating bodies and impacts",()=>{
                var g=BossFight();BossAt(g,BossSpell.FallingEmbers,.77f);int count=0;float min=float.MaxValue,max=0;BossHazard meteor=null;
                foreach(var h in g.Boss.Hazards)if(h.alive&&h.kind==HazardKind.Ember){count++;min=Math.Min(min,h.x);max=Math.Max(max,h.x);Assert(h.radius>=72,"Meteor too small");meteor=h;}
                Assert(count==14&&min<BossEncounter.Left+100&&max>BossEncounter.Right-100,"Shower does not span arena");
                meteor.age=meteor.delay;float speed=meteor.vy;g.Boss.Update(.05f);Assert(meteor.vy>speed,"Meteor did not accelerate under gravity");
                for(int i=0;i<300&&!meteor.impact;i++)g.Boss.Update(1f/120);
                Assert(meteor.impact&&meteor.radius>=90&&g.Boss.Impact>0,"Meteor has no weighted ground burst");
            });
            Check("random spell decks vary by seed and phase two raises damage and tempo",()=>{
                string first=SpellOrder(11),second=SpellOrder(97);Assert(first!=second,"Spell order is fixed");
                var g=BossFight();BossAt(g,BossSpell.CursedBolts,.8f);var before=Array.Find(g.Boss.Hazards,h=>h.alive&&h.kind==HazardKind.Bolt);int damage=before.damage;float windup=g.Boss.Windup;
                TriggerTransformation(g);g.Boss.Update(4.6f);BossAt(g,BossSpell.CursedBolts,.6f);
                var after=Array.Find(g.Boss.Hazards,h=>h.alive&&h.kind==HazardKind.Bolt);Assert(after!=null&&after.damage>damage&&g.Boss.Windup<windup,"Enraged attacks not stronger/faster");
            });
            Check("first boss defeat banishes once and reload resumes safely",()=>{
                var g=BossFight();g.State.flags.Remove(ExileStory.Exiled);g.Player.invulnerable=0;g.Damage(200);
                Assert(g.Story.Stage==ExileStage.Banishment&&!g.Dead&&g.State.deaths==1&&g.State.checkpoint==ExileStory.Refuge,"Defeat did not begin exile");
                float x=g.Player.x;Tick(g,20,new Controls{right=true,attack=true});Assert(g.Player.x==x&&g.Player.action==null,"Banishment accepted input");
                var json=new JavaScriptSerializer();var loaded=new GameSimulation(world,json.Deserialize<SaveData>(json.Serialize(g.State)));
                Assert(loaded.Player.x==ExileStory.RefugeX&&loaded.Story.Stage==ExileStage.Awakening,"Reload did not resume at refuge");
                Tick(g,35,new Controls());g.Update(.02f,new Controls{skip=true});Assert(g.Story.Stage==ExileStage.Awakening&&g.State.health==100,"Skip did not transport");
                Tick(g,180,new Controls());Assert(!g.Story.Active&&g.Player.grounded,"Awakening did not release control");
            });
            Check("wizard equips real upgrades exactly once and return route preserves progress",()=>{
                var g=Fresh();g.Story.Arrive();Tick(g,180,new Controls());g.Story.MeetWizard();int heals=g.State.heals;
                Assert(g.State.equipped.sword=="rift-sword"&&g.State.equipped.armor=="cinder-armor"&&heals>=6,"Wizard gifts missing");
                g.Begin("swing");Assert(CombatSystem.PlayerDamage(g)==62,"Rift blade has no damage upgrade");
                g.Player.action=null;g.Player.invulnerable=0;g.Combat.Receive("ward-check",20,1);Assert(g.State.health==86,"Armor did not mitigate damage");
                g.State.heals--;g.Story.MeetWizard();Assert(g.State.heals==heals-1&&g.State.inventory.FindAll(id=>id=="rift-sword").Count==1,"Wizard duplicated rewards");
                g.Story.Return();Assert(g.Player.Center<BossEncounter.Trigger&&g.State.flags.Contains(ExileStory.Gift),"Return lost progress");
                g.Interact(Array.Find(g.World.objects,o=>o.id=="threshold-rift"));Tick(g,180,new Controls());Assert(g.Player.x==ExileStory.RefugeX,"Threshold rift did not allow revisiting refuge");g.Story.Return();
                g.Player.x=BossEncounter.Trigger;Tick(g,1,new Controls());g.Die();Assert(g.Dead&&!g.Story.Active,"Repeat death replayed exile");
            });
            Check("victory offers the exile route without requiring a defeat",()=>{
                var state=new SaveData();state.flags.Add(BossEncounter.VictoryFlag);var g=new GameSimulation(world,state);
                g.Interact(Array.Find(g.World.objects,o=>o.id=="keeper-rift"));Assert(g.Story.Stage==ExileStage.Awakening&&g.State.deaths==0&&g.State.checkpoint==ExileStory.Refuge,"Victory route missing");
            });
            Check("furnace full route, optional altar and all three flames are reachable",()=>{
                var g=FurnaceGame();g.Combat.Enemies.Clear();
                Route(g,new float[,]{{22950,1460},{23050,1460},{23370,1460},{23850,1460},{24150,1340},{24480,1215}});
                g.Interact(Array.Find(g.World.objects,o=>o.id=="furnace-relic"));Assert(g.State.inventory.Contains("obsidian-sword"),"Upper relic missing");
                Route(g,new float[,]{{24590,1460},{25000,1440},{25430,1440},{25990,1440},{26400,1460},{27150,1460},{27400,1460},{27750,1460},{27950,1460},{28300,1460}});
                Assert(g.State.health==100&&g.State.deaths==0,"Traversal required lava damage or death");
                g.Interact(Array.Find(g.World.objects,o=>o.id=="furnace-bell"));Assert(g.State.flags.Contains(FurnaceWorld.Complete),"Bell did not complete region");
            });
            Check("lava returns to safe ground, ignores dodge immunity and kills normally",()=>{
                var g=FurnaceGame();g.Combat.Enemies.Clear();g.Player.x=23300;g.Player.y=Array.Find(g.World.platforms,s=>s.id=="furnace-walk-0").Height(g.Player.Center)-g.Player.h;Tick(g,1,new Controls());
                float safe=g.Player.x;g.Player.x=23560;g.Player.y=1560-g.Player.h;g.Player.grounded=false;g.Begin("dodge");g.Player.invulnerable=1;
                g.Furnace.Update(.02f);Assert(g.State.health==70&&g.Player.x==safe&&g.Player.grounded,"Lava did not burn/recover");
                g.State.checkpoint="furnace-flame-b";g.State.health=20;g.Player.x=24800;g.Player.y=1560-g.Player.h;g.Player.grounded=false;g.Furnace.Update(2);
                Assert(g.Dead&&!g.Story.Active,"Lava death triggered exile");Tick(g,180,new Controls());Assert(g.Player.x==25430&&g.State.health==100,"Lava death respawn wrong");
            });
            Check("furnace undead are stronger without mutating graveyard moves",()=>{
                var g=FurnaceGame();var z=g.Combat.Enemies.Find(e=>e.id=="furnace-undead-4");g.Combat.Enemies.Clear();g.Combat.Enemies.Add(z);
                Assert(z.burning&&z.maxHealth>160&&z.h>94,"Lava undead not stronger/taller");
                g.Player.x=z.x+70;g.Player.y=z.Feet-g.Player.h;g.Player.invulnerable=1000;z.cooldown=0;g.Combat.Update(.02f);
                Assert(z.attack!=null&&z.attack.move.damage==31.25f,"Lava cleaver damage not increased");
                Assert(Array.Find(g.World.moves,m=>m.id=="cleave").damage==25,"Shared moves were mutated");
            });
            Check("furnace loot, completion and upgraded saves persist exactly once",()=>{
                var g=FurnaceGame();int heals=g.State.heals;var cache=Array.Find(g.World.objects,o=>o.id=="furnace-cache-a");g.Interact(cache);g.Interact(cache);Assert(g.State.heals==heals+3,"Healing duplicated");
                g.State.will=0;var ember=Array.Find(g.World.objects,o=>o.id=="furnace-will");g.Interact(ember);g.Interact(ember);Assert(g.State.will==35,"Will duplicated");
                g.Interact(Array.Find(g.World.objects,o=>o.id=="furnace-relic"));g.Equip("obsidian-sword");g.Begin("swing");Assert(CombatSystem.PlayerDamage(g)==78,"Oathblade damage wrong");g.Player.action.empowered=true;Assert(CombatSystem.PlayerDamage(g)==312,"Oathblade empowerment wrong");g.Player.action=null;
                var bell=Array.Find(g.World.objects,o=>o.id=="furnace-bell");g.Interact(bell);int after=g.State.heals;g.Interact(bell);Assert(g.State.heals==after,"Bell duplicated reward");
                g.State.checkpoint="furnace-flame-c";var json=new JavaScriptSerializer();var loaded=new GameSimulation(world,json.Deserialize<SaveData>(json.Serialize(g.State)));
                Assert(loaded.Player.x==27950&&loaded.State.equipped.sword=="obsidian-sword"&&loaded.State.flags.Contains(FurnaceWorld.Complete),"Dungeon save lost progress");
                loaded.Interact(Array.Find(loaded.World.objects,o=>o.id=="furnace-return"));Tick(loaded,180,new Controls());Assert(loaded.Player.x==ExileStory.RefugeX&&!loaded.Story.Active,"Dungeon return trapped control");
            });
            Console.WriteLine(passed+" C# core checks passed. Unity rendering and Web builds require the Editor.");return 0;
        }
        catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
    static int MeasureSwordDamage(int move,bool empowered)
    {
        var g=Fresh();g.Combat.Enemies.Clear();g.Solids.Clear();g.State.equipped.sword="rusted-sword";
        g.Player.x=5000;g.Player.y=500;g.Begin("swing");var a=g.Player.action;a.move=move;a.empowered=empowered;
        a.time=SwordMotion.Get(a).windup+SwordMotion.Get(a).active*.5f;
        var z=new Enemy{id="damage-target",type="fist",x=4900,y=350,w=300,h=300,health=10000,maxHealth=10000,home=4900};g.Combat.Enemies.Add(z);
        g.Combat.Update(1f/120);int damage=10000-(int)z.health;
        g.Combat.Update(1f/120);Assert(10000-(int)z.health==damage,"Same strike damaged a target twice");return damage;
    }
    static GameSimulation FurnaceGame()
    {var g=Fresh();g.Story.Arrive();Tick(g,180,new Controls());g.Story.MeetWizard();g.Events.Clear();return g;}
    static GameSimulation BossFight()
    {
        var g=Fresh();g.Combat.Enemies.Clear();g.State.flags.Add(BossEncounter.RoadFlag);g.State.flags.Add(ExileStory.Exiled);g.RefreshSolids();
        g.Player.x=BossEncounter.Trigger;g.Player.y=BossEncounter.Floor-g.Player.h;g.Player.invulnerable=1000;g.Boss.Reseed(17);Tick(g,1,new Controls());return g;
    }
    static void BossAt(GameSimulation g,BossSpell spell,float clock)
    {
        for(int i=0;i<6000;i++)
        {
            if(g.Boss.Casting&&g.Boss.Spell==spell&&g.Boss.Clock>=clock)return;
            if(Math.Abs(g.Player.Center-g.Boss.Body.Center)<500)g.Player.x=g.Boss.Body.Center<(BossEncounter.Left+BossEncounter.Right)/2?BossEncounter.Right-100:BossEncounter.Left+80;
            g.Update(1f/120,new Controls());g.Events.Clear();
        }
        throw new Exception("Boss never reached "+spell+" at "+clock);
    }
    static void TriggerTransformation(GameSimulation g)
    {
        g.State.equipped.sword="rusted-sword";
        for(int i=0;i<90&&!g.Boss.Transforming;i++)
        {g.Player.x=g.Boss.Body.x-45;g.Player.y=g.Boss.Body.Feet-g.Player.h;g.Player.facing=1;g.Begin("swing");g.Player.action.time=.30f;g.Boss.Update(.001f);}
        Assert(g.Boss.Transforming,"Could not reach half health through sword hits");
    }
    static string SpellOrder(int seed)
    {
        var g=BossFight();g.Boss.Reseed(seed);var order=new System.Collections.Generic.List<int>();
        for(int i=0;i<9000&&order.Count<5;i++)
        {
            if(Math.Abs(g.Player.Center-g.Boss.Body.Center)<500)g.Player.x=g.Boss.Body.Center<(BossEncounter.Left+BossEncounter.Right)/2?BossEncounter.Right-100:BossEncounter.Left+80;
            g.Events.Clear();g.Update(1f/120,new Controls());foreach(var e in g.Events)if(e.type=="boss-cast"&&g.Boss.Spell!=BossSpell.Repulse)order.Add((int)g.Boss.Spell);
        }
        Assert(order.Count==5&&new System.Collections.Generic.HashSet<int>(order).Count==5,"Shuffled deck omitted an attack");return string.Join(",",order.ConvertAll(v=>v.ToString()).ToArray());
    }
}
