using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using AshenVigil.Core;

namespace AshenVigil.Unity.Editor
{
    // Native Unity camera renders for visual review, using the production meshes and renderer.
    public static class CharacterReview
    {
        public static string Argument(string key,string fallback)
        {var a=Environment.GetCommandLineArgs();for(int i=0;i<a.Length-1;i++)if(a[i]==key)return a[i+1];return fallback;}
        public static void Capture()
        {
            CheckArmMotion();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            string output=Path.GetFullPath(Argument("-vigilCapture","../../artifacts/knight-upgrade"));Directory.CreateDirectory(output);
            var root=new GameObject("Character review");var art=new ArtLibrary();var geometry=new CharacterGeometry();
            var data=JsonUtility.FromJson<WorldData>(Resources.Load<TextAsset>("World/graveyard").text);
            var game=new GameSimulation(data);game.State.inventory.Add("rusted-sword");game.State.equipped.sword="rusted-sword";
            var knight=new KnightView(root.transform,geometry,art,"Steel knight");
            var enemy=new ActorView(root.transform,art,"Grave cleaver",160);
            var cam=new GameObject("Review camera").AddComponent<Camera>();cam.orthographic=true;cam.orthographicSize=.70f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.055f,.065f,.08f);cam.nearClipPlane=.01f;cam.farClipPlane=100;
            game.Player.x=-18;game.Player.y=-game.Player.h;
            for(int i=0;i<70;i++)game.Cape.Update(1f/120,i/120f,game.Player,BodyPose.Traveler(game.Player,0).CapeAnchor(game.Player),game.Solids);
            var z=game.Combat.Enemies.Find(e=>e.type=="axe");z.x=110;z.y=-z.h;z.memory=1;
            for(int i=0;i<20;i++){knight.Traveler(game);enemy.Zombie(z,game);}
            cam.transform.position=new Vector3(.60f,.43f,-6);
            Write(cam,Path.Combine(output,"knight-and-cleaver.png"),1600,1100);
            var heavy=Array.Find(data.moves,m=>m.id=="cleave");
            foreach(float phase in new[]{heavy.windup*.7f,heavy.windup+heavy.active*.6f})
            {
                z.attack=new EnemyAttack{move=heavy,time=phase,facing=-1};
                for(int frame=0;frame<20;frame++){game.Time+=1f/60;enemy.Zombie(z,game);}
                Write(cam,Path.Combine(output,phase<heavy.windup?"cleaver-windup.png":"cleaver-followthrough.png"),1600,1100);
            }
            z.attack=null;z.x=game.Player.x+50;z.y=-z.h;z.health=1;
            game.Solids.Clear();game.Solids.Add(new Surface{x=-1000,y=0,w=3000,h=500});
            game.Begin("swing");game.Player.action.time=.24f;game.Combat.Update(1f/120);game.Player.action=null;
            if(!z.dead)throw new Exception("Evaporation capture did not kill target through blade collision");
            for(int frame=0;frame<42;frame++){game.Time+=1f/60;game.Combat.Update(1f/60);knight.Traveler(game);enemy.Zombie(z,game);}
            Write(cam,Path.Combine(output,"evaporating-will.png"),1600,1100);
            game.RefreshSolids();z.dead=false;z.corpse=null;z.health=z.maxHealth;
            z.x=5000;enemy.Zombie(z,game);cam.orthographicSize=.60f;
            foreach(string mode in new[]{"walk","run","run-left","roll","stagger","sky-combo","low-combo"})
            {
                bool running=mode.StartsWith("run");game.Player.facing=mode=="run-left"?-1:1;
                game.EndFocus();game.Player.action=null;game.Player.stagger=0;game.Player.vx=mode=="walk"?105:running?445*game.Player.facing:0;
                if(mode=="roll"){game.Begin("dodge");game.Player.action.time=.05f;game.Combat.Receive("close-roll",20,1);}
                if(mode=="sky-combo"||mode=="low-combo"){game.Begin("swing");game.Player.action.move=mode=="sky-combo"?7:9;}
                for(int frame=0;frame<30;frame++)
                {
                    game.Time+=1f/60;game.Player.x+=game.Player.vx/60;game.Player.phase+=Mathf.Abs(game.Player.vx)/60/(running?190:70);
                    if(game.Player.action!=null)game.Player.action.time=frame/60f;
                    if(mode=="stagger"){game.Player.stagger=Mathf.Max(0,.5f-frame/60f);game.Player.hurtDirection=-1;}
                    game.Cape.Update(1f/60,game.Time,game.Player,BodyPose.Traveler(game.Player,game.Time).CapeAnchor(game.Player),game.Solids);
                    knight.Traveler(game);cam.transform.position=new Vector3(game.Player.Center*.01f,-game.Player.Feet*.01f+.38f,-6);
                    if(frame==10||frame==20)Write(cam,Path.Combine(output,"detail-"+mode+"-"+frame+".png"),960,960);
                }
            }
            foreach(int face in new[]{1,-1})
            {
                game.EndFocus();game.Player.action=null;game.Player.stagger=0;game.Player.facing=face;game.Player.grounded=true;
                for(int frame=0;frame<140;frame++)
                {
                    game.Player.vx=frame<35?445*face:0;game.Player.x+=game.Player.vx/60;game.Player.phase+=Mathf.Abs(game.Player.vx)/60/190;game.Time+=1f/60;
                    knight.Traveler(game);
                }
                if(Mathf.Abs(knight.IdleLean)>.1f)throw new Exception("Knight retains running lean after stopping");
                cam.transform.position=new Vector3(game.Player.Center*.01f,-game.Player.Feet*.01f+.38f,-6);
                Write(cam,Path.Combine(output,"settled-stop-"+face+".png"),960,960);
            }
            Debug.Log("STOP_POSE_CHECK_PASSED: upright recovery in both directions");
            var comboGame=new GameSimulation(data);
            comboGame.State.inventory.Add("rusted-sword");comboGame.State.equipped.sword="rusted-sword";comboGame.State.will=100;
            comboGame.Combat.Enemies.Clear();comboGame.Solids.Clear();comboGame.Solids.Add(new Surface{x=-1000,y=0,w=3000,h=500});
            comboGame.Player=new Body{x=-18,grounded=true};comboGame.Player.y=-comboGame.Player.h;
            comboGame.Update(1f/60,new Controls{special=true});
            cam.orthographicSize=.95f;cam.transform.position=new Vector3(0,.65f,-6);
            for(int frame=0;frame<20;frame++)knight.Traveler(comboGame);
            Write(cam,Path.Combine(output,"empowered-ready.png"),960,960);
            bool finisher=false;var stages=new System.Collections.Generic.HashSet<string>();
            for(int frame=0;frame<160;frame++)
            {
                comboGame.Update(1f/60,new Controls{attack=!finisher&&frame%7==0});
                var action=comboGame.Player.action;
                if(action!=null&&action.combo==2)finisher=true;
                knight.Traveler(comboGame);cam.transform.position=new Vector3(comboGame.Player.Center*.01f,.65f,-6);
                if(action!=null&&action.kind=="swing")
                {
                    var move=SwordMotion.Get(action);
                    string stage=action.time<move.windup?"windup":action.time<move.windup+move.active?"strike":"recover";
                    string key="combo-"+action.combo+"-"+stage;
                    if(action.time>(stage=="windup"?.12f:stage=="strike"?move.windup+.06f:move.windup+move.active+.08f)&&stages.Add(key))
                        Write(cam,Path.Combine(output,key+".png"),960,960);
                }
            }
            if(!finisher||!comboGame.Player.grounded)throw new Exception("Rendered combo did not complete its jump and landing");
            Write(cam,Path.Combine(output,"combo-landed.png"),960,960);
            Debug.Log("COMBO_RENDER_CHECK_PASSED: two cuts, physical jump and landing, empowerment");
            UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(cam.gameObject);

            root=new GameObject("Graveyard review");var world=new WorldView(root.transform,art,game);knight=new KnightView(root.transform,geometry,art,"Knight");
            var actors=new System.Collections.Generic.List<ActorView>();foreach(var e in game.Combat.Enemies)actors.Add(new ActorView(root.transform,art,e.id,160));
            cam=new GameObject("Game review camera").AddComponent<Camera>();cam.orthographic=true;cam.orthographicSize=2.8f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.025f,.04f,.055f);cam.nearClipPlane=.01f;cam.farClipPlane=100;
            float[] positions={300,2430,7080};string[] names={"spawn","watchman","grounds"};
            for(int i=0;i<positions.Length;i++)
            {
                game.EndFocus();game.Combat.Reset();game.Player=new Body{x=positions[i]};
                var support=Array.Find(data.platforms,s=>positions[i]>=s.x&&positions[i]<s.x+s.w&&s.y==640);
                game.Player.y=support.Height(game.Player.Center)-game.Player.h;game.Cape=new ClothSimulation();
                for(int f=0;f<70;f++)game.Cape.Update(1f/120,f/120f,game.Player,BodyPose.Traveler(game.Player,0).CapeAnchor(game.Player),game.Solids);
                float cx=game.Player.Center+110,cy=game.Player.y-80;
                world.Update(cx,cy,2.8f*200*1366/768f,1,false);
                for(int frame=0;frame<20;frame++){knight.Traveler(game);for(int k=0;k<actors.Count;k++)actors[k].Zombie(game.Combat.Enemies[k],game);}
                cam.transform.position=new Vector3(cx*.01f,-cy*.01f,-10);
                Write(cam,Path.Combine(output,names[i]+".png"),1366,768);
                if(i==1)
                {
                    game.Begin("dodge");game.Player.action.time=.05f;game.Combat.Receive("review",20,1);
                    for(int f=0;f<12;f++){game.Time+=1f/60;game.Player.action.time+=1f/60;knight.Traveler(game);}
                    Write(cam,Path.Combine(output,"perfect-dodge.png"),1366,768);
                }
            }
            game.Combat.Reset();game.Player=new Body{x=2430,invulnerable=30};
            var walkingSurface=Array.Find(data.platforms,s=>s.id=="watchman-ground");
            game.Player.y=walkingSurface.Height(game.Player.Center)-game.Player.h;game.Cape=new ClothSimulation();
            for(int frame=0;frame<180;frame++)
            {
                game.Update(1f/60,new Controls{right=frame<35,left=frame>=35&&frame<65,sprint=frame<65,
                    jump=frame==30||frame==44,attack=frame==90,dash=frame==140});game.Events.Clear();
                float cx=game.Player.Center+110,cy=game.Player.y-80;
                world.Update(cx,cy,2.8f*200*1366/768f,game.Time,false);knight.Traveler(game);
                for(int k=0;k<actors.Count;k++)actors[k].Zombie(game.Combat.Enemies[k],game);
                cam.transform.position=new Vector3(cx*.01f,-cy*.01f,-10);
                if(frame==20||frame==46||frame==102||frame==150)Write(cam,Path.Combine(output,"motion-"+frame+".png"),1366,768);
            }
            Debug.Log("CHARACTER_REVIEW_COMPLETE: "+output);
        }
        static void CheckArmMotion()
        {
            foreach(float yaw in new[]{115f,-115f,0f,180f})
            {
                Vector3 forward=Quaternion.Euler(0,yaw,0)*Vector3.forward,lateral=Vector3.Cross(Vector3.up,forward);
                float min=1,max=-1;
                for(int frame=0;frame<120;frame++)
                {
                    Vector3 elbow,hand;float phase=frame/120f*Mathf.PI*2;
                    KnightView.LocomotionArm(Vector3.zero,forward,.17f,.15f,phase,1,1,out elbow,out hand);
                    if(Mathf.Abs(Vector3.Dot(hand,lateral))>.00001f||Mathf.Abs(Vector3.Dot(elbow,lateral))>.00001f)
                        throw new Exception("Running arm leaves its forward/backward plane");
                    float bend=Vector3.Angle(elbow,hand-elbow);
                    if(bend<79||bend>97)throw new Exception("Running elbow lost its bend");
                    min=Mathf.Min(min,Vector3.Dot(hand,forward));max=Mathf.Max(max,Vector3.Dot(hand,forward));
                    Vector3 otherElbow,otherHand;
                    KnightView.LocomotionArm(Vector3.zero,forward,.17f,.15f,phase+Mathf.PI,1,1,out otherElbow,out otherHand);
                    float firstAngle=Mathf.Atan2(Vector3.Dot(elbow,forward),-elbow.y)*Mathf.Rad2Deg;
                    float otherAngle=Mathf.Atan2(Vector3.Dot(otherElbow,forward),-otherElbow.y)*Mathf.Rad2Deg;
                    if(Mathf.Abs(firstAngle+otherAngle+16)>.001f)throw new Exception("Arms no longer counter-swing");
                }
                if(min>-.04f||max<.20f)throw new Exception("Running hands do not travel behind and ahead of the shoulder");
            }
            Debug.Log("ARM_MOTION_CHECKS_PASSED: full gait, bent elbows, sagittal plane and opposing swings in four orientations");
        }
        public static void Write(Camera cam,string path,int width,int height)
        {
            var rt=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32);rt.antiAliasing=2;
            cam.targetTexture=rt;cam.aspect=width/(float)height;cam.Render();RenderTexture.active=rt;
            var texture=new Texture2D(width,height,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,width,height),0,0);texture.Apply();
            File.WriteAllBytes(path,texture.EncodeToPNG());RenderTexture.active=null;cam.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(texture);
        }
    }
}
