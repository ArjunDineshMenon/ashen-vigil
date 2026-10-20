using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using AshenVigil.Core;

namespace AshenVigil.Unity
{
    // A no-save rendering/combat smoke test. Immunity allows every spell to be captured;
    // core checks separately verify damage, avoidance, death and checkpoint behaviour.
    public sealed class BossPlayerReview
    {
        readonly GameSimulation game;
        readonly double start;
        readonly HashSet<string> shots=new HashSet<string>();
        readonly bool layoutOnly;
        string output;double last,measured,lastAttack,victory=-1;int frames,slow;float worst;bool done,primed;
        public BossPlayerReview(GameSimulation game)
        {
            this.game=game;start=last=Time.realtimeSinceStartupAsDouble;Application.runInBackground=true;
            var args=Environment.GetCommandLineArgs();for(int i=0;i<args.Length-1;i++)if(args[i]=="-vigil-capture"){output=args[i+1];Directory.CreateDirectory(output);}
            layoutOnly=Array.IndexOf(args,"-vigil-layout-review")>=0;
            game.State.flags.Add(BossEncounter.RoadFlag);game.State.checkpoint="keeper-flame";game.RefreshSolids();
            game.State.inventory.Add("rusted-sword");game.State.equipped.sword="rusted-sword";game.State.will=100;
            game.Player=new Body{x=18470,y=BossEncounter.Floor-74,invulnerable=1000};game.Cape=new ClothSimulation();
            game.Boss.Reseed(17);
        }
        public Controls Next()
        {
            double now=Time.realtimeSinceStartupAsDouble,elapsed=now-start;float dt=(float)(now-last);last=now;
            if(elapsed>3){frames++;measured+=dt;worst=Mathf.Max(worst,dt);if(dt>1f/30)slow++;}
            var b=game.Boss;
            if(layoutOnly&&elapsed>5)Capture("narrow-layout");
            if(layoutOnly&&elapsed>6&&!done)
            {done=true;Capture("narrow-layout");Debug.Log("BOSS_LAYOUT_REVIEW_COMPLETE size="+Screen.width+"x"+Screen.height);Application.Quit();return new Controls();}
            if(b.Casting)
            {
                string stage=b.Clock<b.Windup?"preparation":b.Recovering?"recovery":"active";
                float threshold=stage=="preparation"?b.Windup-.2f:stage=="active"?b.Windup+(b.Spell==BossSpell.FallingEmbers?1.2f:.3f):b.Windup+b.Duration+.2f;
                if(b.Clock>threshold)Capture((b.Enraged?"enraged-":"first-")+b.Spell+"-"+stage);
            }
            if(b.Transforming&&b.TransformTime>1.8f)Capture("mana-gathering");
            if(b.Transforming&&b.TransformTime>3.8f)Capture("transformation-burst");
            if(b.Jumping&&b.Body.vy>0)Capture("leaping-gatekeeper");
            if(b.Defeated&&victory<0)victory=elapsed;
            if(victory>=0&&elapsed-victory>1)Capture("victory");
            if(victory>=0&&elapsed-victory>.45f)Capture("death-explosion");
            if(victory>=0&&elapsed-victory>2.3f)Capture("evaporated-enemy-felled");
            if(!done&&(elapsed>180||(victory>=0&&elapsed-victory>4)))
            {
                done=true;Debug.Log("BOSS_PLAYER_REVIEW_COMPLETE defeated="+b.Defeated+" health="+b.Health+" captures="+shots.Count+" averageFPS="+(frames/Math.Max(.001,measured)).ToString("F1")+" worstFrameMs="+(worst*1000).ToString("F1")+" framesOver33ms="+slow+" size="+Screen.width+"x"+Screen.height+" gpu="+SystemInfo.graphicsDeviceName+" reviewImmunity=true");
                Application.Quit(b.Defeated?0:1);
            }
            if(elapsed<26||b.Defeated)return new Controls();
            float dx=(b.Body.x-44)-game.Player.x;bool hit=now-lastAttack>.14;if(hit)lastAttack=now;
            bool charge=!primed;if(charge)primed=true;
            return new Controls{right=dx>6||(Mathf.Abs(dx)<6&&game.Player.facing<0),left=dx< -6,sprint=Mathf.Abs(dx)>140,attack=Mathf.Abs(dx)<100&&game.Player.facing==1&&hit,special=charge};
        }
        void Capture(string name)
        {if(shots.Add(name)&&output!=null)ScreenCapture.CaptureScreenshot(Path.Combine(output,name+".png"));}
    }
}
