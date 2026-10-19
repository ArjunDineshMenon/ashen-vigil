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
            game.Player=new Body{x=18470,invulnerable=1000};game.Player.y=BossEncounter.Floor-game.Player.h;
            var world=new WorldView(root.transform,art,game);var knight=new KnightView(root.transform,geo,art,"Knight");var boss=new GatekeeperView(root.transform,geo,art);
            var cam=new GameObject("Encounter camera").AddComponent<Camera>();cam.orthographic=true;cam.orthographicSize=4.1f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.025f,.025f,.035f);cam.nearClipPlane=.01f;cam.farClipPlane=100;
            var shots=new HashSet<string>();
            for(int frame=0;frame<1700;frame++)
            {
                game.Update(1f/60,new Controls());game.Events.Clear();knight.Traveler(game);boss.Update(game);
                float cx=(game.Player.Center+game.Boss.Body.Center)/2,cy=BossEncounter.Floor-250;
                world.Update(cx,cy,4.1f*200*1366/768f,game.Time,false);cam.transform.position=new Vector3(cx*.01f,-cy*.01f,-10);
                if(frame==30)CharacterReview.Write(cam,Path.Combine(output,"encounter.png"),1366,768);
                var b=game.Boss;if(!b.Casting)continue;
                string stage=b.Clock<b.Windup?"warning":b.Recovering?"recovery":"release";
                float threshold=stage=="warning"?b.Windup-.23f:stage=="recovery"?b.Windup+b.Duration+.20f:b.Windup+.23f;
                string key=b.Spell+"-"+stage;
                if(b.Clock>threshold&&shots.Add(key))CharacterReview.Write(cam,Path.Combine(output,key+".png"),1366,768);
            }
            cam.orthographicSize=2.65f;cam.transform.position=new Vector3(game.Boss.Body.Center*.01f,-BossEncounter.Floor*.01f+2,-10);
            CharacterReview.Write(cam,Path.Combine(output,"gatekeeper-detail.png"),1200,1000);
            if(shots.Count!=15)throw new Exception("Missing spell phase captures: "+shots.Count);
            Debug.Log("GATEKEEPER_REVIEW_COMPLETE: all five spell warnings, releases and recovery windows rendered");
        }
    }
}
