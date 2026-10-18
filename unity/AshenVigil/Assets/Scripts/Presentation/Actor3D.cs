using System;
using System.Collections.Generic;
using UnityEngine;
using AshenVigil.Core;

namespace AshenVigil.Unity
{
    public sealed class Actor3D : IDisposable
    {
        readonly CharacterGeometry geo;
        readonly Transform root,rig,torso,head,sword;
        readonly Transform[] hips=new Transform[2],knees=new Transform[2],arms=new Transform[2],elbows=new Transform[2],hands=new Transform[2];
        readonly List<MeshRenderer> surfaces=new List<MeshRenderer>();
        readonly MaterialPropertyBlock glow=new MaterialPropertyBlock();
        readonly string type;
        readonly SpriteRenderer shadow,aura,healthBack,health;
        readonly Mesh capeMesh;
        readonly Transform capeRoot;
        readonly Vector3[] capePoints=new Vector3[45];
        readonly Vector2[] capeUV=new Vector2[45];
        readonly MeshRenderer capeRenderer;
        readonly TrailRenderer swordTrail;
        readonly Material trailMaterial;
        float yaw;
        readonly bool[] planted=new bool[2];
        readonly Vector3[] footPlants=new Vector3[2];
        public Actor3D(Transform parent,CharacterGeometry geometry,ArtLibrary art,string name,string kind="knight")
        {
            geo=geometry;type=kind;root=CharacterGeometry.Joint(parent,name+" · 3D rig",Vector3.zero);
            rig=CharacterGeometry.Joint(root,"Body pivot",new Vector3(0,-.34f,0));
            torso=CharacterGeometry.Joint(rig,"Spine",new Vector3(0,.49f,0));
            bool knight=type=="knight";
            if(knight)KnightTorso();else DeadTorso();
            head=CharacterGeometry.Joint(torso,"Neck",new Vector3(0,.35f,0));
            if(knight)KnightHead();else DeadHead();
            head.localScale=Vector3.one*(knight?.72f:.78f);
            for(int i=0;i<2;i++)BuildLimb(i,knight);
            sword=CharacterGeometry.Joint(parent,name+" weapon",Vector3.zero);
            if(knight)Sword();else if(type=="axe")Cleaver();else if(type=="bow")Bow();
            shadow=art.Create(parent,name+" contact shadow","fog",130);shadow.color=new Color(0,0,0,.8f);
            aura=art.Create(parent,name+" violet aura","fog",205);aura.color=new Color(.65f,.12f,1,.45f);aura.enabled=false;
            healthBack=art.Create(parent,name+" health back","solid",250);healthBack.color=new Color(.06f,.035f,.025f);
            health=art.Create(parent,name+" health","solid",251);health.color=new Color(.9f,.36f,.12f);
            capeRoot=CharacterGeometry.Joint(parent,name+" cloth",Vector3.zero);
            capeMesh=new Mesh{name="Simulated three dimensional cape"};capeMesh.MarkDynamic();
            var tris=new List<int>();for(int y=0;y<9;y++)for(int x=0;x<5;x++)
            {capeUV[y*5+x]=new Vector2(x/4f,y/8f);if(y<8&&x<4){int a=y*5+x;tris.Add(a);tris.Add(a+5);tris.Add(a+1);tris.Add(a+1);tris.Add(a+5);tris.Add(a+6);}}
            capeMesh.vertices=capePoints;capeMesh.uv=capeUV;capeMesh.triangles=tris.ToArray();
            capeRoot.gameObject.AddComponent<MeshFilter>().sharedMesh=capeMesh;capeRenderer=capeRoot.gameObject.AddComponent<MeshRenderer>();capeRenderer.sharedMaterial=geo.cape;capeRenderer.sortingOrder=176;capeRenderer.enabled=knight;
            var tip=CharacterGeometry.Joint(sword,"Blade tip",Vector3.up*.92f);
            swordTrail=tip.gameObject.AddComponent<TrailRenderer>();swordTrail.time=.1f;swordTrail.minVertexDistance=.018f;swordTrail.startWidth=.055f;swordTrail.endWidth=0;swordTrail.sortingOrder=205;
            trailMaterial=new Material(art.Material);swordTrail.sharedMaterial=trailMaterial;swordTrail.startColor=new Color(.75f,.87f,1,.65f);swordTrail.endColor=new Color(.5f,.7f,1,0);swordTrail.emitting=false;
        }
        void Part(Transform parent,string name,Mesh mesh,Material mat,float x,float y,float z,float w,float h,float d)
        {surfaces.Add(geo.Part(parent,name,mesh,mat,new Vector3(x,y,z),new Vector3(w,h,d)));}
        void KnightTorso()
        {
            Part(torso,"Mail hauberk",geo.plate,geo.mail,0,.16f,0,.36f,.38f,.24f);
            Part(torso,"Ridged breastplate",geo.plate,geo.steel,0,.19f,-.045f,.40f,.30f,.25f);
            Part(torso,"Central breast ridge",geo.plate,geo.edge,0,.19f,-.17f,.018f,.27f,.018f);
            Part(torso,"Gorget",geo.plate,geo.steel,0,.32f,0,.25f,.075f,.23f);
            Part(torso,"Leather belt",geo.plate,geo.leather,0,-.015f,0,.34f,.055f,.24f);
            Part(torso,"Buckle",geo.plate,geo.edge,0,-.015f,-.135f,.06f,.045f,.012f);
            for(int i=0;i<3;i++)Part(torso,"Overlapping fauld "+i,geo.plate,i==2?geo.edge:geo.steel,0,-.05f-i*.036f,0,.35f+i*.023f,.045f,.26f+i*.018f);
            for(int side=-1;side<=1;side+=2)
            {
                Part(torso,"Mail skirt",geo.cloth,geo.mail,side*.13f,-.13f,-.02f,.17f,.16f,.12f);
                Part(torso,"Tasset",geo.plate,geo.steel,side*.12f,-.14f,-.13f,.16f,.18f,.045f);
                for(int i=0;i<3;i++)Part(torso,"Breastplate rivet",geo.round,geo.edge,side*.11f,.11f+i*.065f,-.145f,.009f,.009f,.009f);
            }
        }
        void KnightHead()
        {
            Part(head,"Mail coif",geo.round,geo.mail,0,.055f,0,.22f,.20f,.23f);
            Part(head,"Pointed bascinet",geo.helmet,geo.steel,0,.11f,0,.245f,.255f,.25f);
            Part(head,"Black visor slit",geo.plate,geo.dark,0,.125f,-.123f,.205f,.027f,.016f);
            Part(head,"Visor brow",geo.plate,geo.edge,0,.145f,-.115f,.208f,.011f,.025f);
            Part(head,"Visor face plate",geo.plate,geo.steel,0,.075f,-.121f,.195f,.075f,.08f);
            Part(head,"Nasal ridge",geo.plate,geo.edge,0,.087f,-.162f,.018f,.10f,.019f);
            for(int x=-2;x<=2;x++)for(int y=0;y<2;y++)if(x!=0)
                Part(head,"Breathing vent",geo.round,geo.dark,x*.033f,.066f+y*.021f,-.158f,.012f,.012f,.006f);
            for(int side=-1;side<=1;side+=2)Part(head,"Visor hinge",geo.round,geo.edge,side*.12f,.12f,0,.025f,.028f,.025f);
        }
        void DeadTorso()
        {
            Part(torso,"Wasted rib cage",geo.plate,geo.skin,0,.15f,0,.34f,.38f,.23f);
            Part(torso,"Sunken abdomen",geo.round,geo.dark,0,.02f,-.112f,.15f,.17f,.024f);
            for(int i=0;i<6;i++)for(int side=-1;side<=1;side+=2)
                Part(torso,"Exposed rib",geo.round,geo.bone,side*(.065f+i*.004f),.07f+i*.035f,-.109f,.12f,.012f,.024f);
            Part(torso,"Spine",geo.plate,geo.bone,0,.17f,.125f,.04f,.31f,.035f);
            Part(torso,"Torn grave coat",geo.cloth,geo.leather,-.17f,.30f,.02f,.16f,.48f,.1f);
            Part(torso,"Burial belt",geo.plate,geo.leather,0,-.02f,0,.34f,.065f,.23f);
            for(int i=-1;i<=1;i++)Part(torso,"Ragged skirt",geo.cloth,i==0?geo.leather:geo.mail,i*.12f,-.055f,-.09f,.16f,.25f,.12f);
            if(type=="axe")Part(torso,"Broken iron cuirass",geo.plate,geo.rust,.035f,.19f,-.08f,.34f,.24f,.19f);
            if(type=="bow")Part(torso,"Quiver",geo.plate,geo.leather,.12f,.19f,.19f,.13f,.41f,.14f);
        }
        void DeadHead()
        {
            Part(head,"Distorted skull",geo.helmet,geo.skin,0,.09f,-.035f,.20f,.25f,.22f);
            Part(head,"Hanging jaw",geo.plate,geo.skin,.008f,-.006f,-.09f,.135f,.070f,.13f);
            Part(head,"Open mouth",geo.plate,geo.dark,.007f,.022f,-.141f,.09f,.042f,.017f);
            for(int side=-1;side<=1;side+=2)
            {
                Part(head,"Hollow eye socket",geo.round,geo.dark,side*.045f,.115f,-.134f,.050f,.032f,.015f);
                Part(head,"Unblinking eye",geo.round,geo.eye,side*.045f,.114f,-.143f,.009f,.012f,.009f);
                Part(head,"Heavy brow",geo.plate,geo.skin,side*.049f,.137f,-.12f,.065f,.014f,.026f);
                Part(head,"Cheek bone",geo.round,geo.skin,side*.067f,.065f,-.122f,.043f,.037f,.028f);
            }
            Part(head,"Nose cavity",geo.plate,geo.dark,0,.075f,-.15f,.031f,.038f,.018f);
            for(int i=0;i<6;i++)Part(head,"Broken tooth",geo.plate,geo.bone,.007f+(i-2.5f)*.012f,.035f,-.151f,.008f,.014f+(i%2)*.005f,.008f);
        }
        void BuildLimb(int i,bool knight)
        {
            int side=i==0?-1:1;Material armor=knight?geo.steel:geo.skin;
            hips[i]=CharacterGeometry.Joint(rig,"Hip "+i,new Vector3(side*.105f,.49f,0));
            Part(hips[i],"Thigh",geo.plate,knight?geo.mail:geo.leather,0,-.125f,0,.145f,.25f,.16f);
            if(knight)Part(hips[i],"Cuisse",geo.plate,armor,0,-.12f,-.025f,.16f,.225f,.17f);
            knees[i]=CharacterGeometry.Joint(hips[i],"Knee "+i,new Vector3(0,-.245f,0));
            Part(knees[i],"Knee cap",geo.plate,knight?geo.steel:geo.skin,0,0,-.035f,.12f,.085f,.07f);
            Part(knees[i],"Greave",geo.plate,armor,0,-.12f,0,.12f,.23f,.14f);
            Part(knees[i],"Sabatons",geo.round,knight?geo.steel:geo.leather,0,-.225f,-.045f,.12f,.067f,.23f);
            if(knight)for(int j=0;j<3;j++)Part(knees[i],"Foot lames",geo.plate,geo.edge,0,-.205f,-.04f-j*.04f,.13f,.018f,.045f);
            arms[i]=CharacterGeometry.Joint(torso,"Shoulder "+i,new Vector3(side*.225f,.28f,0));
            Part(arms[i],"Upper arm",geo.plate,knight?geo.mail:geo.skin,0,-.10f,0,.115f,.21f,.13f);
            Part(arms[i],"Pauldron",geo.helmet,knight?geo.steel:(type=="axe"?geo.rust:geo.skin),0,-.02f,0,.18f,.145f,.19f);
            if(knight)for(int j=0;j<3;j++)Part(arms[i],"Shoulder lames",geo.plate,geo.edge,0,-.045f-j*.033f,-.01f,.18f-j*.02f,.025f,.19f-j*.02f);
            elbows[i]=CharacterGeometry.Joint(arms[i],"Elbow "+i,new Vector3(0,-.21f,0));
            Part(elbows[i],"Couter",geo.plate,knight?geo.steel:geo.skin,0,0,0,.115f,.07f,.12f);
            Part(elbows[i],"Vambrace",geo.plate,armor,0,-.09f,0,.105f,.18f,.12f);
            hands[i]=CharacterGeometry.Joint(elbows[i],"Wrist "+i,new Vector3(0,-.19f,0));
            Part(hands[i],"Gauntlet",geo.plate,armor,0,-.025f,0,.095f,.085f,.09f);
            for(int finger=0;finger<4;finger++)Part(hands[i],"Finger plates",geo.plate,knight?geo.steel:geo.skin,(finger-1.5f)*.018f,-.055f,-.018f,.016f,.035f,.035f);
        }
        void Sword()
        {
            Part(sword,"Fullered blade",geo.blade,geo.steel,0,0,0,1,1,1);
            Part(sword,"Cross guard",geo.plate,geo.edge,0,.015f,0,.22f,.025f,.04f);
            Part(sword,"Bound grip",geo.plate,geo.leather,0,-.095f,0,.035f,.17f,.04f);
            Part(sword,"Pommel",geo.round,geo.edge,0,-.19f,0,.055f,.065f,.035f);
        }
        void Cleaver()
        {
            Part(sword,"Axe haft",geo.plate,geo.wood,0,.32f,0,.055f,.8f,.065f);
            Part(sword,"Heavy cleaver",geo.plate,geo.rust,.11f,.64f,0,.39f,.28f,.07f);
            Part(sword,"Exposed cutting edge",geo.plate,geo.steel,.28f,.64f,0,.035f,.25f,.04f);
        }
        void Bow()
        {
            for(int i=0;i<10;i++)
            {
                float a=-1.3f+i*.26f;var t=geo.Part(sword,"Bent yew",geo.plate,geo.wood,new Vector3(Mathf.Cos(a)*.2f-.12f,Mathf.Sin(a)*.46f,0),new Vector3(.035f,.14f,.04f));
                t.transform.localRotation=Quaternion.Euler(0,0,-a*Mathf.Rad2Deg*.5f);surfaces.Add(t);
            }
            Part(sword,"Bow string",geo.plate,geo.bone,-.065f,0,0,.007f,.88f,.007f);
        }
        void Pose(Body b,GameSimulation game,bool undead)
        {
            float scale=b.h*.01f,realDt=Application.isPlaying?Time.unscaledDeltaTime:1f/60;
            int facing=b.action!=null&&b.action.kind=="swing"?b.action.facing:b.facing;
            yaw=Mathf.MoveTowardsAngle(yaw,-facing*60,realDt*650);
            bool roll=b.action!=null&&b.action.kind=="dodge"&&b.weave<=0;
            var pose=BodyPose.Traveler(b,game.Time);float bow=undead?0:pose.rest;
            root.localScale=Vector3.one*scale;
            root.position=new Vector3(b.Center*.01f,-b.Feet*.01f+scale*.34f,undead?-.55f:-.75f);
            root.rotation=Quaternion.Euler(0,0,roll?-facing*b.action.time/.32f*360:0)*Quaternion.Euler(0,yaw,0);
            float cycle=b.phase*Mathf.PI*2,run=Mathf.Clamp01(Mathf.Abs(b.vx)/220);
            torso.localPosition=new Vector3(0,.49f-bow*.18f-(roll?.17f:0)-(b.weave>0?.12f:0)+Mathf.Cos(cycle*2)*run*.015f,0);
            torso.localRotation=Quaternion.Euler(-(undead?18:0)-bow*48-(roll?30:0)-Mathf.Abs(b.lean)*45-(b.weave>0?22:0),0,undead?Mathf.Sin(game.Time*2+b.x)*3:0);
            head.localRotation=Quaternion.Euler(bow*18,0,undead?12+Mathf.Sin(game.Time*1.5f)*5:0);
            for(int i=0;i<2;i++)
            {
                float swing=Mathf.Sin(cycle+i*Mathf.PI)*run*(undead?38:32);
                hips[i].localPosition=new Vector3((i==0?-.105f:.105f),.49f-bow*.17f-(roll?.17f:0),0);
                hips[i].localRotation=Quaternion.Euler(bow>0?(i==0?-65:45):roll?-65:!b.grounded?(i==0?-38:22):swing,0,0);
                knees[i].localRotation=Quaternion.Euler(bow>0?90:roll?115:!b.grounded?55:Mathf.Max(0,-swing)*1.3f,0,0);
                arms[i].localRotation=Quaternion.Euler(bow>0?-45:roll?-70:-swing*.8f-(undead?22:0),0,(i==0?-1:1)*8);
                elbows[i].localRotation=Quaternion.Euler(bow>0?-65:-18,0,0);
                if(b.grounded&&bow==0&&!roll&&b.weave<=0)PlantFoot(i,b,game,scale);
                else planted[i]=false;
            }
            ArtLibrary.Place(shadow,b.Center,b.Feet+1,b.w*1.9f,9);shadow.color=new Color(0,0,0,b.grounded?.75f:.22f);
        }
        void PlantFoot(int side,Body b,GameSimulation game,float size)
        {
            float cycle=Mathf.Repeat(b.phase+side*.5f,1),stance=Mathf.Abs(b.vx)>220?.40f:.54f;
            bool moving=Mathf.Abs(b.vx)>10,onFloor=!moving||cycle<stance;
            Vector3 target;
            if(onFloor)
            {
                if(!planted[side]||Mathf.Abs(footPlants[side].x-b.Center*.01f)>size*.65f)
                    footPlants[side]=new Vector3((b.Center+b.facing*(moving?b.h*.29f:(side==0?-6:6)))*.01f,-b.Feet*.01f,hips[side].position.z);
                target=footPlants[side];planted[side]=true;
            }
            else
            {
                planted[side]=false;float t=(cycle-stance)/(1-stance);
                target=new Vector3(b.Center*.01f+b.facing*Mathf.Lerp(-.32f,.30f,t)*size,-b.Feet*.01f+Mathf.Sin(t*Mathf.PI)*size*.18f,hips[side].position.z);
            }
            float ground=b.Feet,best=18;foreach(var s in game.Solids)if(target.x*100>=s.x&&target.x*100<=s.x+s.w){float y=s.Height(target.x*100),d=Mathf.Abs(y-b.Feet);if(d<best){ground=y;best=d;}}
            float lift=onFloor?0:Mathf.Sin((cycle-stance)/(1-stance)*Mathf.PI)*size*.18f;
            target.y=-ground*.01f+lift+.025f*size;
            Vector3 start=hips[side].position,delta=target-start;float upper=.245f*size,lower=.225f*size,distance=Mathf.Clamp(delta.magnitude,.001f,(upper+lower)*.999f);
            Vector3 axis=delta.normalized,bend=Vector3.Cross(Vector3.forward,axis).normalized*b.facing;
            float along=(upper*upper+distance*distance-lower*lower)/(2*distance),off=Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
            Vector3 knee=start+axis*along+bend*off;
            hips[side].rotation=Quaternion.FromToRotation(root.rotation*Vector3.down,knee-start)*root.rotation;
            knees[side].rotation=Quaternion.FromToRotation(root.rotation*Vector3.down,target-knees[side].position)*root.rotation;
        }
        void AimArm(int side,Vector3 target,float size)
        {
            Vector3 shoulder=arms[side].position,delta=target-shoulder;float len=.21f*size,lower=.19f*size;
            float d=Mathf.Clamp(delta.magnitude,.001f,(len+lower)*.999f);Vector3 axis=delta.normalized;
            float along=(len*len+d*d-lower*lower)/(2*d),offset=Mathf.Sqrt(Mathf.Max(0,len*len-along*along));
            Vector3 bend=Vector3.Cross(axis,Vector3.forward).normalized;
            Vector3 elbow=shoulder+axis*along+bend*offset;
            arms[side].rotation=Quaternion.FromToRotation(Vector3.down,elbow-shoulder);
            elbows[side].rotation=Quaternion.FromToRotation(Vector3.down,target-elbows[side].position);
        }
        public void Traveler(GameSimulation game)
        {
            var p=game.Player;root.gameObject.SetActive(true);Pose(p,game,false);healthBack.enabled=health.enabled=false;
            float intensity=p.weave>0?1:game.FocusRemaining>0?.6f:0;
            glow.SetColor("_Glow",new Color(.55f,.045f,1)*intensity);
            foreach(var r in surfaces)r.SetPropertyBlock(glow);
            aura.enabled=intensity>0;
            if(aura.enabled){ArtLibrary.Place(aura,p.Center,p.Feet-p.h*.5f,p.h*1.7f,p.h*1.7f);aura.transform.position+=Vector3.back;}
            bool equipped=!string.IsNullOrEmpty(game.State.equipped.sword);sword.gameObject.SetActive(equipped);
            var a=p.action;float angle=.45f;
            if(a!=null&&a.kind=="swing")
            {float t=a.time;angle=t<.17f?Mathf.Lerp(.9f,a.combo==1?1.2f:-2.15f,t/.17f):t<.30f?(a.combo==1?1.2f-(t-.17f)/.13f*2.9f:-1.7f+(t-.17f)/.13f*2.9f):Mathf.Lerp(a.combo==1?-1.7f:1.2f,.9f,(t-.30f)/.23f);}
            if(a!=null&&(a.kind=="rest"||a.kind=="dodge"))angle=-1.8f;
            Vector3 direction=new Vector3(Mathf.Cos(angle)*(a!=null?a.facing:p.facing),-Mathf.Sin(angle),0);
            var hand=new Vector3(p.Center*.01f,-(p.Feet-p.h*.57f)*.01f,-.94f)+direction*.18f;
            if(equipped){sword.position=hand;sword.rotation=Quaternion.FromToRotation(Vector3.up,direction);sword.localScale=new Vector3(.74f,.60f,.74f);AimArm(1,sword.TransformPoint(new Vector3(0,-.09f,0)),p.h*.01f);}
            swordTrail.emitting=equipped&&CombatSystem.Blade(p).HasValue;
            swordTrail.startColor=intensity>0?new Color(.7f,.25f,1,.8f):new Color(.75f,.88f,1,.65f);
            UpdateCape(game);
        }
        void UpdateCape(GameSimulation game)
        {
            var nodes=game.Cape.Nodes;capeRenderer.enabled=nodes!=null;if(nodes==null)return;
            float size=game.Player.h/74;
            for(int row=0;row<9;row++)for(int col=0;col<5;col++)
            {
                float u=(col-2)/2f,width=(.10f+row*.012f)*size;
                var n=nodes[row];float fold=Mathf.Sin(game.Time*4-row*.7f+col*1.1f)*row*.002f;
                capePoints[row*5+col]=new Vector3(n.x*.01f+u*width*.65f,-n.y*.01f+fold,-.69f+u*width*.75f+Mathf.Sin(game.Time*3-row*.8f+u*4)*row*.006f);
            }
            capeMesh.vertices=capePoints;capeMesh.RecalculateNormals();capeMesh.RecalculateBounds();
        }
        public void Zombie(Enemy z,GameSimulation game)
        {
            bool visible=Mathf.Abs(z.Center-game.Player.Center)<1500;root.gameObject.SetActive(visible);sword.gameObject.SetActive(visible&&type!="fist"&&!z.dead);shadow.enabled=visible;
            health.enabled=healthBack.enabled=visible&&!z.dead&&(z.memory>0||z.health<z.maxHealth);capeRenderer.enabled=false;aura.enabled=false;
            if(!visible){swordTrail.emitting=false;return;}
            Pose(z,game,true);
            if(z.dead)
            {
                swordTrail.emitting=false;
                float fall=Mathf.Clamp01(z.deathTime*3);
                if(z.corpse!=null)root.position=new Vector3(z.corpse[2].x*.01f,-z.corpse[2].y*.01f+.06f,-.55f);
                root.rotation=Quaternion.Euler(0,0,-z.facing*85*fall)*Quaternion.Euler(0,yaw,0);
                return;
            }
            ArtLibrary.Place(healthBack,z.Center,z.y-12,54,5);ArtLibrary.Place(health,z.Center-27+27*z.health/z.maxHealth,z.y-12,54*z.health/z.maxHealth,3);
            var a=z.attack;var strike=CombatSystem.EnemyStrike(z);float angle=.7f;
            if(a!=null){float wind=Mathf.Clamp01(a.time/a.move.windup);angle=a.time<a.move.windup?Mathf.Lerp(.7f,-2.1f,wind):strike.HasValue?Mathf.Atan2(strike.Value.ey-strike.Value.y,(strike.Value.ex-strike.Value.x)*z.facing):.7f;}
            var direction=new Vector3(Mathf.Cos(angle)*z.facing,-Mathf.Sin(angle),0);
            Vector3 hand=new Vector3(z.Center*.01f,-(z.Feet-z.h*.61f)*.01f,-.72f)+direction*(type=="fist"?.37f:.22f);
            if(a!=null||type!="fist")AimArm(1,hand,z.h*.01f);
            if(type=="bow"){hand=new Vector3((z.Center+z.facing*29)*.01f,-(z.y+32)*.01f,-.72f);AimArm(1,hand,z.h*.01f);sword.rotation=Quaternion.Euler(0,0,0);}
            else sword.rotation=Quaternion.FromToRotation(Vector3.up,direction);
            sword.position=hand;sword.localScale=Vector3.one*(type=="axe"?.86f:.72f);
            bool tell=a!=null&&a.time<a.move.windup&&a.time>a.move.windup-.20f;
            glow.SetColor("_Glow",tell?new Color(.5f,.13f,.025f):Color.black);
            foreach(var r in surfaces)if(r.sharedMaterial!=geo.eye)r.SetPropertyBlock(glow);
            swordTrail.emitting=type=="axe"&&strike.HasValue;
        }
        public void Dispose()
        {
            UnityEngine.Object.Destroy(root.gameObject);UnityEngine.Object.Destroy(sword.gameObject);UnityEngine.Object.Destroy(capeRoot.gameObject);
            UnityEngine.Object.Destroy(shadow.gameObject);UnityEngine.Object.Destroy(aura.gameObject);UnityEngine.Object.Destroy(health.gameObject);UnityEngine.Object.Destroy(healthBack.gameObject);
            UnityEngine.Object.Destroy(capeMesh);UnityEngine.Object.Destroy(trailMaterial);
        }
    }
}
