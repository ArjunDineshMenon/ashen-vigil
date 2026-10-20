using System;
using System.Collections.Generic;

namespace AshenVigil.Core
{
    public enum ExileStage { None, Banishment, Awakening }
    // Persistent progress is committed before the cinematic; reloading always resumes safely.
    public sealed class ExileStory
    {
        public const string Exiled="exile-reached",Gift="wizard-gift",Refuge="ember-refuge";
        public const float RefugeX=21260,Floor=1460;
        readonly GameSimulation game;
        public ExileStage Stage {get;private set;}
        public float Clock {get;private set;}
        public bool Active {get{return Stage!=ExileStage.None;}}
        public float CapturedX {get;private set;}
        public ExileStory(GameSimulation game)
        {this.game=game;if(game.State.checkpoint==Refuge&&game.State.flags.Contains(Exiled)&&!game.State.flags.Contains(Gift))Stage=ExileStage.Awakening;}
        public bool TryBanish()
        {
            if(!game.Boss.Active||game.State.flags.Contains(Exiled))return false;
            game.State.deaths++;game.State.flags.Add(Exiled);game.State.checkpoint=Refuge;
            Stage=ExileStage.Banishment;Clock=0;CapturedX=game.Player.Center;
            game.Player.action=null;game.Player.specialReady=false;game.Player.vx=game.Player.vy=game.Player.knockback=game.Player.dash=0;
            game.Player.weave=game.Player.stagger=0;game.EndFocus();game.ClearInput();game.Near=null;
            game.Boss.Abort();game.Emit("exile-start");game.Emit("save");return true;
        }
        public void Update(float dt,bool skip)
        {
            Clock+=dt;
            if(Stage==ExileStage.Awakening)game.Player.action=new ActionState{kind="rest",name="The Cinder Refuge",time=Clock,facing=1};
            if(Stage==ExileStage.Banishment)
            {
                float lift=Maths.Clamp((Clock-.8f)/1.2f,0,1);
                game.Player.x=CapturedX-game.Player.w/2+Maths.Clamp((Clock-3.2f)/2,0,1)*180;
                game.Player.y=Floor-game.Player.h-lift*140;game.Player.grounded=false;
                if(Clock>=6.5f||(skip&&Clock>=.5f))Arrive();
            }
            else if(Stage==ExileStage.Awakening&&(Clock>=2.8f||(skip&&Clock>=.5f)))
            {Stage=ExileStage.None;game.Player.action=null;game.Emit("inscription","You were cast beyond death. Find the blue-robed keeper beside the flame.","The Cinder Refuge");game.Emit("save");}
        }
        public void Arrive()
        {
            if(!game.State.flags.Contains(Exiled))game.State.flags.Add(Exiled);
            game.State.checkpoint=Refuge;game.Respawn(false);Stage=ExileStage.Awakening;Clock=0;
            game.Player.action=new ActionState{kind="rest",name="The Cinder Refuge",facing=1};game.Emit("exile-arrival");game.Emit("save");
        }
        public void MeetWizard()
        {
            if(game.State.flags.Contains(Gift))
            {game.Emit("read","Beyond these arches, the dead burn without end. Use the blue Will in your blade. The fires are safe; the molten rivers are not. The rift beside me leads back to your former world.","Maerun, keeper of embers");return;}
            game.State.flags.Add(Gift);
            foreach(string id in new[]{"rift-sword","cinder-armor"})if(!game.State.inventory.Contains(id))game.State.inventory.Add(id);
            game.State.equipped.sword="rift-sword";game.State.equipped.armor="cinder-armor";
            game.State.heals=Math.Max(game.State.heals,6);game.State.will=100;game.State.health=100;
            game.Emit("read","The Gatekeeper casts its victims here to be forgotten. Yet your Will survived.\n\nTake the Riftforged Sword and Cinderward Armor. Both are equipped. Your Will is restored and you carry at least six healing draughts.\n\nPress V to awaken the blade, then strike. Cross the furnace cloister; seek the bell at its far end.","Maerun’s covenant");
            game.RefreshSolids();game.Emit("save");
        }
        public void Return()
        {game.State.checkpoint="keeper-flame";game.Respawn(false);}
    }
    public static class ExileWorld
    {
        public static WorldData Expand(WorldData source)
        {
            if(Array.Exists(source.objects,o=>o.id==ExileStory.Refuge))return source;
            var platforms=new List<Surface>(source.platforms);
            platforms.Add(new Surface{id="refuge-floor",x=20800,y=1460,w=1600,h=900,kind="crypt"});
            platforms.Add(new Surface{id="refuge-west-wall",x=20740,y=400,w=60,h=1960,kind="wall"});
            var gates=new List<Surface>(source.gates);
            gates.Add(new Surface{id="wizard-ward",x=22150,y=400,w=45,h=1960,flag=ExileStory.Gift});
            var objects=new List<WorldObject>(source.objects);
            objects.Add(new WorldObject{id=ExileStory.Refuge,type="flame",name="The Cinder Refuge",x=ExileStory.RefugeX,y=1460,terrainId="refuge-floor"});
            objects.Add(new WorldObject{id="maerun",type="wizard",x=21430,y=1460});
            objects.Add(new WorldObject{id="refuge-return",type="return-rift",x=20990,y=1460});
            objects.Add(new WorldObject{id="keeper-rift",type="exile-rift",x=19920,y=1460});
            objects.Add(new WorldObject{id="threshold-rift",type="exile-rift",x=17900,y=1460});
            objects.Add(new WorldObject{id="refuge-sanctuary",type="sanctuary",x=21260,y=1460});
            objects.Add(new WorldObject{id="refuge-arch",type="arch",x=22150,y=1460,w=240,h=700});
            var items=new List<Item>(source.items);
            items.Add(new Item{id="rift-sword",name="Riftforged Sword",type="weapon",slot="sword",description="A tempered blade of blue Will. Stronger than the pilgrim’s steel."});
            items.Add(new Item{id="cinder-armor",name="Cinderward Armor",type="armor",slot="armor",description="Maerun’s warded plate. Reduces incoming weapon and spell damage by 30 percent."});
            var regions=new List<Region>(source.regions);regions.Add(new Region{id="refuge",name="The Cinder Refuge",numeral="IX",tone="ember",description="A small mercy beyond the veil.",x=20740,end=22400});
            return new WorldData{width=22400,height=source.height,version=source.version,spawn=source.spawn,regions=regions.ToArray(),platforms=platforms.ToArray(),gates=gates.ToArray(),objects=objects.ToArray(),items=items.ToArray(),ladders=source.ladders,encounters=source.encounters,moves=source.moves};
        }
    }
}
