using System;
using System.Collections.Generic;
namespace AshenVigil.Core
{
    public sealed class FurnaceHazards
    {
        readonly GameSimulation game;Body body;Point safe;float cooldown;
        public FurnaceHazards(GameSimulation game){this.game=game;}
        public void Update(float dt)
        {
            var p=game.Player;if(p.x<22400||game.Story.Active||game.Dead){body=null;return;}
            if(body!=p){body=p;var cp=Array.Find(game.World.objects,o=>o.id==game.State.checkpoint);safe=new Point(cp==null?ExileStory.RefugeX:cp.x,cp==null?1460:cp.y);}
            cooldown=Math.Max(0,cooldown-dt);
            if(p.grounded)foreach(var s in game.Solids)
                if(p.Center>s.x+30&&p.Center<s.x+s.w-30&&Math.Abs(s.Height(p.Center)-p.Feet)<2&&Math.Abs(s.Slope(p.Center))<=Maths.Walkable)
                    safe=new Point(p.x,p.Feet);
            foreach(var pit in FurnaceWorld.Lava)
            {
                if(p.x+p.w<=pit.x||p.x>=pit.x+pit.w||p.Feet<pit.y||cooldown>0)continue;
                // Lava is a contact hazard, not an attack: a roll cannot weave through a river.
                p.invulnerable=0;game.Damage(30);game.Emit("lava-burn");cooldown=1.2f;
                if(game.Dead)return;
                p.x=safe.x;p.y=safe.y-p.h;p.vx=p.vy=p.knockback=0;p.grounded=true;p.jumps=0;p.airDashed=false;p.invulnerable=1;
                game.Cape=new ClothSimulation();return;
            }
        }
    }
    public static class FurnaceWorld
    {
        public const string Complete="furnace-cleared";
        public static readonly Surface[] Lava={
            new Surface{x=23500,y=1555,w=220,h=650},new Surface{x=24720,y=1555,w=200,h=650},
            new Surface{x=26080,y=1555,w=220,h=650},new Surface{x=27450,y=1555,w=200,h=650}};
        public static WorldData Expand(WorldData source)
        {
            if(Array.Exists(source.platforms,s=>s.id=="furnace-walk-0"))return source;
            var platforms=new List<Surface>(source.platforms);
            platforms.Add(new Surface{id="furnace-walk-0",kind="basalt",x=22400,y=1460,w=1100,h=900,surface=new[]{new Point(0,0),new Point(400,-45),new Point(750,-45),new Point(1100,0)}});
            platforms.Add(new Surface{id="furnace-walk-1",kind="basalt",x=23720,y=1460,w=1000,h=900,surface=new[]{new Point(0,0),new Point(250,30),new Point(700,30),new Point(1000,-20)}});
            platforms.Add(new Surface{id="furnace-walk-2",kind="basalt",x=24920,y=1440,w=1160,h=920});
            platforms.Add(new Surface{id="furnace-walk-3",kind="basalt",x=26300,y=1460,w=1150,h=900,surface=new[]{new Point(0,0),new Point(300,-50),new Point(650,-50),new Point(1150,0)}});
            platforms.Add(new Surface{id="furnace-walk-4",kind="basalt",x=27650,y=1460,w=900,h=900});
            platforms.Add(new Surface{id="furnace-step",kind="basalt",x=24080,y=1340,w=140,h=32,oneWay=true});
            platforms.Add(new Surface{id="furnace-altar",kind="basalt",x=24200,y=1215,w=390,h=45,oneWay=true});
            platforms.Add(new Surface{id="furnace-end",kind="wall",x=28550,y=450,w=80,h=1910});
            var objects=new List<WorldObject>(source.objects);
            Action<string,string,float,string,string,int> add=(id,type,x,support,item,count)=>{
                var s=platforms.Find(p=>p.id==support);objects.Add(new WorldObject{id=id,type=type,x=x,y=s.Height(x),terrainId=support,item=item,count=count,name=id=="furnace-flame-a"?"The Ashen Cloister":id=="furnace-flame-b"?"The Crucible Vigil":"The Last Ember"});};
            add("furnace-flame-a","flame",23050,"furnace-walk-0",null,1);
            add("furnace-flame-b","flame",25430,"furnace-walk-2",null,1);
            add("furnace-flame-c","flame",27950,"furnace-walk-4",null,1);
            add("furnace-cache-a","chest",22740,"furnace-walk-0","healing-draught",3);
            add("furnace-cache-b","chest",25950,"furnace-walk-2","healing-draught",3);
            add("furnace-cache-c","chest",26800,"furnace-walk-3","healing-draught",3);
            add("furnace-relic","chest",24480,"furnace-altar","obsidian-sword",1);
            add("furnace-will","chest",24000,"furnace-walk-1","will-ember",1);
            add("furnace-bell","furnace-bell",28300,"furnace-walk-4",null,1);
            add("furnace-return","furnace-return",28150,"furnace-walk-4",null,1);
            objects.Add(new WorldObject{id="furnace-warning",type="inscription",x=22550,y=platforms.Find(s=>s.id=="furnace-walk-0").Height(22550),title="The furnace remembers",text="The living must cross above the molten rivers. Falling costs health and returns you to firm ground. Rest at the three flames. The upper altar holds tempered steel; ring the far bell to open a road home."});
            for(int i=0;i<10;i++)
            {
                float x=22480+i*620;
                objects.Add(new WorldObject{id="furnace-pillar-"+i,type="great-column",x=x,y=1500,h=850});
                objects.Add(new WorldObject{id="furnace-light-"+i,type="hanging-lantern",x=x+260,y=1060});
                if(i%2==0)objects.Add(new WorldObject{id="furnace-arch-"+i,type="arch",x=x+150,y=1490,w=300,h=700});
                else objects.Add(new WorldObject{id="furnace-statue-"+i,type="statue",x=x+160,y=1480,h=290});
            }
            var encounters=new List<Encounter>(source.encounters);
            float[] spawn={22520,23370,23900,24500,25040,25840,26500,27050,27320,27740};
            for(int i=0;i<spawn.Length;i++)
            {float x=spawn[i];var support=platforms.Find(s=>s.id.StartsWith("furnace-walk-")&&x>=s.x&&x<s.x+s.w);encounters.Add(new Encounter{id="furnace-undead-"+i,type=i%3==1?"axe":i%3==2?"bow":"fist",x=x,floor=support.Height(x)});}
            var items=new List<Item>(source.items);
            items.Add(new Item{id="obsidian-sword",name="Obsidian Oathblade",slot="sword",type="weapon",description="Recovered from the high altar. 78 base damage; a heavier, fire-tempered edge. Equip it from your relics."});
            items.Add(new Item{id="will-ember",name="Crystallized Will",type="consumable",description="A soul sealed in volcanic glass. Restores 35 Will on collection."});
            var regions=new List<Region>(source.regions);regions.Add(new Region{id="furnace",name="The Furnace Cloister",numeral="X",tone="lava",x=22400,end=28650,description="A cathedral built above the fires of exile."});
            return new WorldData{width=28650,height=source.height,version=source.version,spawn=source.spawn,regions=regions.ToArray(),platforms=platforms.ToArray(),gates=source.gates,objects=objects.ToArray(),items=items.ToArray(),encounters=encounters.ToArray(),ladders=source.ladders,moves=source.moves};
        }
    }
}
