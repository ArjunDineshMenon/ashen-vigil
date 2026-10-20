using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using AshenVigil.Core;
namespace AshenVigil.Unity
{
    // Opt-in, no-save native review of the actual defeat/arrival/reward state machine.
    public sealed class StoryPlayerReview
    {
        readonly GameSimulation game;readonly double start;readonly HashSet<string> captures=new HashSet<string>();
        string output;bool defeated,done;
        public StoryPlayerReview(GameSimulation game)
        {
            this.game=game;start=Time.realtimeSinceStartupAsDouble;Application.runInBackground=true;
            string[] args=Environment.GetCommandLineArgs();for(int i=0;i<args.Length-1;i++)if(args[i]=="-vigil-capture"){output=args[i+1];Directory.CreateDirectory(output);}
            game.State.flags.Add(BossEncounter.RoadFlag);game.RefreshSolids();game.Player.x=18570;game.Player.y=BossEncounter.Floor-game.Player.h;
        }
        public Controls Next()
        {
            double elapsed=Time.realtimeSinceStartupAsDouble-start;
            if(elapsed>2&&!defeated){defeated=true;game.Player.invulnerable=0;game.Damage(200);}
            if(game.Story.Stage==ExileStage.Banishment&&game.Story.Clock>1.8f)Capture("tentacle-capture");
            if(game.Story.Stage==ExileStage.Banishment&&game.Story.Clock>4)Capture("dimensional-rift");
            if(game.Story.Stage==ExileStage.Awakening&&game.Story.Clock>1.5f)Capture("refuge-awakening");
            bool gifted=game.State.flags.Contains(ExileStory.Gift);if(gifted)Capture("wizard-covenant");
            if(elapsed>18&&!done)
            {done=true;Debug.Log("STORY_REVIEW_COMPLETE gifted="+gifted+" deaths="+game.State.deaths+" checkpoint="+game.State.checkpoint+" captures="+captures.Count);Application.Quit(gifted?0:1);}
            if(game.Story.Active||!defeated||game.Player.x<20740)return new Controls();
            float dx=21430-game.Player.Center;
            return new Controls{right=dx>35,left=dx< -35,interact=!gifted&&Mathf.Abs(dx)<60};
        }
        void Capture(string name){if(captures.Add(name)&&output!=null)ScreenCapture.CaptureScreenshot(Path.Combine(output,name+".png"));}
    }
}
