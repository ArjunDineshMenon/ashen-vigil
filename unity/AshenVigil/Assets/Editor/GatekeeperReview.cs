using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor.SceneManagement;
using AshenVigil.Core;

namespace AshenVigil.Unity.Editor
{
    public static class GatekeeperReview
    {
        public static void Capture()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            string output=Path.GetFullPath(CharacterReview.Argument("-vigilCapture","../../artifacts/gatekeeper-review"));Directory.CreateDirectory(output);
            var root=new GameObject("Gatekeeper review");var art=new ArtLibrary();var geo=new CharacterGeometry();
            var game=new GameSimulation(JsonUtility.FromJson<WorldData>(Resources.Load<TextAsset>("World/graveyard").text));
            game.State.flags.Add(BossEncounter.RoadFlag);game.RefreshSolids();game.State.equipped.sword="rusted-sword";
            game.Boss.Reseed(17);
            game.Player=new Body{x=18470,invulnerable=1000};game.Player.y=BossEncounter.Floor-game.Player.h;
            var world=new WorldView(root.transform,art,game);var knight=new KnightView(root.transform,geo,art,"Knight");var boss=new GatekeeperView(root.transform,geo,art);
            var cam=new GameObject("Encounter camera").AddComponent<Camera>();cam.orthographic=true;cam.orthographicSize=4.1f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.025f,.025f,.035f);cam.nearClipPlane=.01f;cam.farClipPlane=100;
            var shots=new HashSet<string>();
            for(int frame=0;frame<3600;frame++)
            {
                game.Update(1f/60,new Controls());game.Events.Clear();knight.Traveler(game);boss.Update(game);
                float cx=(game.Player.Center+game.Boss.Body.Center)/2,cy=BossEncounter.Floor-250;
                world.Update(cx,cy,4.1f*200*1366/768f,game.Time,false);cam.transform.position=new Vector3(cx*.01f,-cy*.01f,-10);
                if(frame==30)CharacterReview.Write(cam,Path.Combine(output,"encounter.png"),1366,768);
                var b=game.Boss;if(!b.Casting)continue;
                string stage=b.Clock<b.Windup?"preparation":b.Recovering?"recovery":"release";
                float threshold=stage=="preparation"?b.Windup-.23f:stage=="recovery"?b.Windup+b.Duration+.20f:b.Windup+.23f;
                string key=b.Spell+"-"+stage;
                if(b.Clock>threshold&&shots.Add(key))CharacterReview.Write(cam,Path.Combine(output,key+".png"),1366,768);
            }
            cam.orthographicSize=2.65f;cam.transform.position=new Vector3(game.Boss.Body.Center*.01f,-BossEncounter.Floor*.01f+2,-10);
            CharacterReview.Write(cam,Path.Combine(output,"gatekeeper-detail.png"),1200,1000);
            for(int i=0;i<5;i++)if(!shots.Contains(((BossSpell)i)+"-release"))throw new Exception("Missing spell release: "+(BossSpell)i);
            for(int hit=0;hit<50&&!game.Boss.Transforming;hit++)
            {game.Player.x=game.Boss.Body.x-45;game.Player.y=game.Boss.Body.Feet-game.Player.h;game.Player.facing=1;game.Begin("swing");game.Player.action.time=.3f;game.Boss.Update(.001f);}
            cam.orthographicSize=4.4f;
            for(int frame=0;frame<300;frame++)
            {
                game.Update(1f/60,new Controls());knight.Traveler(game);boss.Update(game);
                float cx=game.Boss.Body.Center,cy=BossEncounter.Floor-260;world.Update(cx,cy,4.4f*200*1366/768f,game.Time,false);cam.transform.position=new Vector3(cx*.01f,-cy*.01f,-10);
                if(frame==120||frame==280)CharacterReview.Write(cam,Path.Combine(output,frame==120?"mana-transformation.png":"enraged-form.png"),1366,768);
            }
            if(!game.Boss.Enraged)throw new Exception("Transformation did not finish");
            Debug.Log("GATEKEEPER_REVIEW_COMPLETE: randomized attacks, sculpted model and transformation rendered");
        }
    }
}
