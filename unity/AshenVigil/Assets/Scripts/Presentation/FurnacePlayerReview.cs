using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using AshenVigil.Core;
namespace AshenVigil.Unity
{
    // No-save native traversal: real input, optional altar, combat, checkpoints and return.
    // Review immunity isolates presentation/traversal; core checks exercise damage/death.
    public sealed class FurnacePlayerReview
    {
        readonly GameSimulation game;readonly double start;readonly HashSet<string> shots=new HashSet<string>();
        readonly float[,] points={{22520,1460},{23050,1460},{23370,1460},{23850,1460},{24150,1340},{24480,1215},{24590,1460},{25000,1440},{25430,1440},{25990,1440},{26400,1460},{27150,1460},{27400,1460},{27750,1460},{27950,1460},{28300,1460}};
        string output;int index,frames,slow;double last,measured,lastAttack,exitAt=-1;float worst;bool combatDone,returned,done;
        public FurnacePlayerReview(GameSimulation g)
        {
            game=g;start=last=Time.realtimeSinceStartupAsDouble;Application.runInBackground=true;
            string[] args=Environment.GetCommandLineArgs();for(int i=0;i<args.Length-1;i++)if(args[i]=="-vigil-capture"){output=args[i+1];Directory.CreateDirectory(output);}
            g.State.flags.Add(ExileStory.Exiled);g.State.flags.Add(ExileStory.Gift);g.State.checkpoint=ExileStory.Refuge;
            g.State.inventory.Add("rift-sword");g.State.inventory.Add("cinder-armor");g.State.equipped.sword="rift-sword";g.State.equipped.armor="cinder-armor";g.State.heals=6;g.Respawn(false);
        }
        public Controls Next()
        {
            double now=Time.realtimeSinceStartupAsDouble,elapsed=now-start;float dt=(float)(now-last);last=now;
            if(elapsed>3){frames++;measured+=dt;worst=Mathf.Max(worst,dt);if(dt>1f/30)slow++;}
            game.Player.invulnerable=1000;
            if(elapsed>150){Finish(false);return new Controls();}
            if(returned){if(!game.Story.Active){Capture("return-to-maerun");Finish(true);}return new Controls();}
            var p=game.Player;var first=game.Combat.Enemies.Find(e=>e.id=="furnace-undead-0");
            if(!combatDone&&Mathf.Abs(p.Center-first.Center)<160)
            {
                Capture("ember-undead");
                if(first.dead){combatDone=true;index=Math.Max(index,1);}
                else
                {float dx=first.Center-p.Center;bool hit=now-lastAttack>.16;if(hit)lastAttack=now;return new Controls{right=dx>58||(dx>0&&p.facing<0),left=dx< -58||(dx<0&&p.facing>0),attack=hit};}
            }
            if(p.Center>23510&&p.Center<23710)Capture("lava-crossing");
            if(index>=points.GetLength(0))
            {
                if(exitAt<0){game.Interact(Array.Find(game.World.objects,o=>o.id=="furnace-bell"));Capture("furnace-bell");exitAt=now;}
                if(now-exitAt>1.2){game.Interact(Array.Find(game.World.objects,o=>o.id=="furnace-return"));returned=true;}
                return new Controls();
            }
            float x=points[index,0],floor=points[index,1];var s=Array.Find(game.World.platforms,v=>v.y==floor&&x>=v.x&&x<=v.x+v.w);float target=s.Height(x),delta=x-p.Center;
            if(Mathf.Abs(delta)<24&&Mathf.Abs(p.Feet-s.Height(p.Center))<3&&p.grounded)
            {
                if(index==1||index==8||index==14){string id=index==1?"furnace-flame-a":index==8?"furnace-flame-b":"furnace-flame-c";game.Interact(Array.Find(game.World.objects,o=>o.id==id));Capture(id);}
                if(index==5){game.Interact(Array.Find(game.World.objects,o=>o.id=="furnace-relic"));game.Equip("obsidian-sword");Capture("upper-altar");}
                index++;return new Controls();
            }
            bool thin=Array.Exists(game.World.platforms,v=>v.oneWay&&p.Center>=v.x&&p.Center<=v.x+v.w&&Mathf.Abs(p.Feet-v.Height(p.Center))<3);
            bool drop=p.grounded&&target>p.Feet+3&&Mathf.Abs(delta)<90&&thin;
            bool jump=drop||(p.grounded&&(Mathf.Abs(delta)>65||target<p.Feet-3))||(!p.grounded&&p.jumps==1&&p.vy> -35);
            float brake=p.vx*Mathf.Abs(p.vx)/(2*(p.grounded?2100:1350));
            return new Controls{right=delta-brake>7,left=delta-brake< -7,jump=jump,down=drop,sprint=!p.grounded||Mathf.Abs(delta)>160};
        }
        void Finish(bool success)
        {
            if(done)return;done=true;success&=combatDone&&game.State.flags.Contains(FurnaceWorld.Complete)&&game.State.inventory.Contains("obsidian-sword");
            Debug.Log("FURNACE_REVIEW_COMPLETE success="+success+" waypoint="+index+" killed="+combatDone+" captures="+shots.Count+" fps="+(frames/Math.Max(.001,measured)).ToString("F1")+" worstMs="+(worst*1000).ToString("F1")+" over33ms="+slow+" gpu="+SystemInfo.graphicsDeviceName+" reviewImmunity=true");Application.Quit(success?0:1);
        }
        void Capture(string name){if(shots.Add(name)&&output!=null)ScreenCapture.CaptureScreenshot(Path.Combine(output,name+".png"));}
    }
}
