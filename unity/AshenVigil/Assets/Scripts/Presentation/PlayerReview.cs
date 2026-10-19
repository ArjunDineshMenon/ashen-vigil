using System;
using System.IO;
using UnityEngine;
using AshenVigil.Core;

namespace AshenVigil.Unity
{
    // Explicit local verification mode. It never reads or writes the player's save.
    public sealed class PlayerReview
    {
        readonly GameSimulation game;
        readonly double started;
        double measured,last;
        int frames,slowFrames;
        float worst;
        bool focused,done,rewarded,died,primed;
        string captures;
        int captureIndex;
        public PlayerReview(GameSimulation simulation)
        {
            game=simulation;started=last=Time.realtimeSinceStartupAsDouble;
            Application.runInBackground=true;
            var args=Environment.GetCommandLineArgs();for(int i=0;i<args.Length-1;i++)if(args[i]=="-vigil-capture"){captures=args[i+1];Directory.CreateDirectory(captures);}
            game.State.inventory.Add("rusted-sword");game.State.equipped.sword="rusted-sword";
            game.State.will=100;
            Place();
        }
        void Place()
        {
            game.Player=new Body{x=2430,invulnerable=30};
            var ground=Array.Find(game.World.platforms,s=>s.id=="watchman-ground");
            game.Player.y=ground.Height(game.Player.Center)-game.Player.h;
            game.Cape=new ClothSimulation();game.Combat.Reset();
        }
        public Controls Next()
        {
            double now=Time.realtimeSinceStartupAsDouble,elapsed=now-started;
            float dt=(float)(now-last);last=now;
            if(elapsed>3&&!done){frames++;measured+=dt;worst=Mathf.Max(worst,dt);if(dt>1f/30)slowFrames++;}
            if(elapsed>20&&!done)
            {
                done=true;
                Debug.Log("PLAYER_REVIEW_COMPLETE frames="+frames+" averageFPS="+(frames/Math.Max(.001,measured)).ToString("F1")+
                    " worstFrameMs="+(worst*1000).ToString("F1")+" framesOver33ms="+slowFrames+" size="+Screen.width+"x"+Screen.height+
                    " gpu="+SystemInfo.graphicsDeviceName);
                Application.Quit();
            }
            if(!focused&&elapsed>8){focused=true;game.Begin("dodge");game.Player.action.time=.05f;game.Player.invulnerable=0;game.Combat.Receive("native-review",10,1);game.Player.invulnerable=30;}
            if(!rewarded&&elapsed>11.4)
            {
                rewarded=true;Place();var z=game.Combat.Enemies[0];z.x=game.Player.x+50;z.y=game.Player.Feet-z.h;z.health=1;
                game.Player.facing=1;game.Begin("swing");game.Player.action.time=.24f;
                // Exercise the real blade -> death -> evaporation -> Will path without touching saves.
                game.Combat.Update(1f/120);
            }
            if(!died&&elapsed>16)
            {died=true;game.State.checkpoint="spawn-flame";game.Player.invulnerable=0;game.Damage(100);}
            double[] moments={.7,1.25,2.35,3.5,8.3,12.8,16.9,18.1,19.4};
            if(captures!=null&&captureIndex<moments.Length&&elapsed>moments[captureIndex])
            {ScreenCapture.CaptureScreenshot(Path.Combine(captures,"native-"+captureIndex+".png"));captureIndex++;}
            if(!died&&(game.Player.x>3010||game.Player.x<2370||game.Player.y>700))Place();
            int phase=(int)(elapsed*60)%360;
            if(elapsed<4)
            {
                bool charge=!primed&&elapsed>.25;if(charge)primed=true;
                return new Controls{special=charge,attack=elapsed>1&&elapsed<2.05&&phase%7==0};
            }
            return new Controls{right=phase<160,left=phase>=180&&phase<330,sprint=phase<65,
                up=phase>=80&&phase<180,down=phase>=180&&phase<260,
                jump=phase==55||phase==72,attack=phase%8==0,dash=phase==260};
        }
    }
}
