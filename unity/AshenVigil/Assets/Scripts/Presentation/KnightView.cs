using System;
using System.Collections.Generic;
using UnityEngine;
using AshenVigil.Core;

namespace AshenVigil.Unity
{
    public sealed class KnightView : IDisposable
    {
        readonly Transform root,model,sword;
        readonly Dictionary<string,Transform> bones=new Dictionary<string,Transform>();
        readonly Dictionary<string,Quaternion> bind=new Dictionary<string,Quaternion>();
        readonly Dictionary<string,Vector3> positions=new Dictionary<string,Vector3>();
        readonly Material armor,trailMaterial;
        readonly Renderer[] renderers;
        readonly List<SkinnedMeshRenderer> reviewSkins=new List<SkinnedMeshRenderer>();
        readonly List<Mesh> reviewMeshes=new List<Mesh>();
        readonly List<MeshRenderer> reviewRenderers=new List<MeshRenderer>();
        readonly MaterialPropertyBlock properties=new MaterialPropertyBlock();
        readonly MaterialPropertyBlock bladeProperties=new MaterialPropertyBlock();
        readonly MeshRenderer bladeRenderer;
        readonly SpriteRenderer swordGlow;
        readonly SpriteRenderer shadow,aura;
        readonly Vector3[] plantedFoot=new Vector3[2],liftOff=new Vector3[2];
        readonly bool[] planted=new bool[2];
        readonly Vector3[] lastFeet=new Vector3[2],settleStart=new Vector3[2];
        readonly float[] settling={1,1};
        readonly TrailRenderer trail;
        readonly Mesh capeMesh;
        readonly Vector3[] capeVertices=new Vector3[45];
        readonly GameObject capeObject;
        Vector3 modelOffset;
        float yaw=115,speed,previousTime=-1,bodyDrop,dropVelocity,runBlend,leanAngle,twistAngle,lastSpeed,braking;
        Body lastBody;
        ActionState lastAttack;
        float attackRootX;
        bool wasMoving;
        public float IdleLean {get{return leanAngle;}}
        public KnightView(Transform parent,CharacterGeometry geometry,ArtLibrary art,string name)
        {
            root=CharacterGeometry.Joint(parent,name+" imported knight",Vector3.zero);
            var source=Resources.Load<GameObject>("Characters/RustyKnight/RustyKnight");
            if(source==null)throw new InvalidOperationException("The supplied RustyKnight model has not imported.");
            model=UnityEngine.Object.Instantiate(source,root).transform;model.name="Weighted rusty spike armor";
            foreach(var animator in model.GetComponentsInChildren<Animator>())animator.enabled=false;
            renderers=model.GetComponentsInChildren<Renderer>();
            Bounds bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
            float height=bounds.size.y;model.localScale/=height;
            modelOffset=new Vector3(-bounds.center.x,-bounds.min.y,-bounds.center.z)/height;model.localPosition=modelOffset;
            armor=new Material(Resources.Load<Shader>("VigilArmor"));armor.mainTexture=Resources.Load<Texture2D>("Characters/RustyKnight/armor-basecolor");
            foreach(var r in renderers){r.sharedMaterial=armor;r.sortingOrder=180;var skin=r as SkinnedMeshRenderer;if(skin!=null)skin.updateWhenOffscreen=true;}
            if(!Application.isPlaying)foreach(var r in renderers)
            {
                var skin=r as SkinnedMeshRenderer;if(skin==null)continue;
                // Camera.Render in edit mode does not run the player skinning stage.
                var snapshot=new Mesh();var proxy=new GameObject("Editor baked pose");proxy.transform.SetParent(skin.transform,false);
                proxy.AddComponent<MeshFilter>().sharedMesh=snapshot;var display=proxy.AddComponent<MeshRenderer>();display.sharedMaterial=armor;display.sortingOrder=180;
                reviewSkins.Add(skin);reviewMeshes.Add(snapshot);reviewRenderers.Add(display);skin.enabled=false;
            }
            foreach(var t in model.GetComponentsInChildren<Transform>())
            {bones[t.name]=t;bind[t.name]=t.localRotation;positions[t.name]=t.localPosition;}
            foreach(string required in new[]{"hips","chest","head","thigh.L","shin.L","foot.L","upperArm.R","forearm.R","hand.R"})
                if(!bones.ContainsKey(required))throw new InvalidOperationException("Armor rig missing "+required);
            sword=CharacterGeometry.Joint(root,"Longsword",Vector3.zero);
            bladeRenderer=geometry.Part(sword,"Steel blade",geometry.blade,geometry.steel,Vector3.zero,Vector3.one);
            geometry.Part(sword,"Crossguard",geometry.plate,geometry.edge,new Vector3(0,.01f,0),new Vector3(.19f,.025f,.045f));
            geometry.Part(sword,"Leather grip",geometry.plate,geometry.leather,new Vector3(0,-.075f,0),new Vector3(.035f,.14f,.04f));
            geometry.Part(sword,"Pommel",geometry.round,geometry.edge,new Vector3(0,-.16f,0),new Vector3(.055f,.055f,.035f));
            var tip=CharacterGeometry.Joint(sword,"Trailing edge",Vector3.up*.94f);
            trail=tip.gameObject.AddComponent<TrailRenderer>();trail.time=.12f;trail.minVertexDistance=.008f;trail.startWidth=.09f;trail.endWidth=.003f;trail.sortingOrder=207;
            trailMaterial=new Material(art.Material);trail.sharedMaterial=trailMaterial;trail.startColor=new Color(.78f,.88f,1,.68f);trail.endColor=new Color(.8f,.9f,1,0);trail.emitting=false;
            shadow=art.Create(parent,"Knight contact", "fog",130);aura=art.Create(parent,"Perfect roll aura","fog",205);
            swordGlow=art.Create(parent,"Will along the blade","fog",206);swordGlow.enabled=false;
            capeObject=new GameObject("Knight cape");capeObject.transform.SetParent(parent,false);
            capeMesh=new Mesh{name="Weighted cape folds"};capeMesh.MarkDynamic();var uv=new Vector2[45];var triangles=new List<int>();
            for(int row=0;row<9;row++)for(int col=0;col<5;col++){int k=row*5+col;uv[k]=new Vector2(col/4f,row/8f);if(row<8&&col<4)triangles.AddRange(new[]{k,k+5,k+1,k+1,k+5,k+6});}
            capeMesh.vertices=capeVertices;capeMesh.uv=uv;capeMesh.triangles=triangles.ToArray();
            capeObject.AddComponent<MeshFilter>().sharedMesh=capeMesh;var capeRenderer=capeObject.AddComponent<MeshRenderer>();capeRenderer.sharedMaterial=geometry.cape;capeRenderer.sortingOrder=175;
        }
        Transform Bone(string name){return bones[name];}
        static float Smooth(float value,float target,float rate,float dt){return Mathf.Lerp(value,target,1-Mathf.Exp(-rate*dt));}
        // Shoulder-relative sagittal motion: no lateral sweep toward the torso centre.
        // Flexion is anatomical (straight arm = 0), independent of FBX bone axes.
        public static void LocomotionArm(Vector3 shoulder,Vector3 forward,float upperLength,float lowerLength,
            float phase,float movement,float run,out Vector3 elbow,out Vector3 hand)
        {
            forward=Vector3.ProjectOnPlane(forward,Vector3.up).normalized;
            float swing=-Mathf.Sin(phase)*movement;
            float upperAngle=(swing*Mathf.Lerp(24,48,run)-run*8)*Mathf.Deg2Rad;
            float flexion=Mathf.Lerp(18,88,run)+swing*run*8;
            float forearmAngle=upperAngle+flexion*Mathf.Deg2Rad;
            elbow=shoulder+upperLength*(forward*Mathf.Sin(upperAngle)-Vector3.up*Mathf.Cos(upperAngle));
            hand=elbow+lowerLength*(forward*Mathf.Sin(forearmAngle)-Vector3.up*Mathf.Cos(forearmAngle));
        }
        void Tilt(string bone,float degrees,int face){var t=Bone(bone);t.rotation=Quaternion.AngleAxis(-face*degrees,Vector3.forward)*t.rotation;}
        static void Reach(Transform upper,Transform lower,Transform end,Vector3 target,Vector3 guide)
        {
            Vector3 start=upper.position,delta=target-start;float a=Vector3.Distance(start,lower.position),b=Vector3.Distance(lower.position,end.position);
            float d=Mathf.Clamp(delta.magnitude,.001f,(a+b)*.995f);Vector3 axis=delta.normalized;
            Vector3 bend=Vector3.ProjectOnPlane(guide-start,axis).normalized;
            if(bend.sqrMagnitude<.1f)bend=Vector3.Cross(axis,Vector3.forward).normalized;
            float along=(a*a+d*d-b*b)/(2*d),offset=Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            Vector3 joint=start+axis*along+bend*offset;
            upper.rotation=Quaternion.FromToRotation(lower.position-start,joint-start)*upper.rotation;
            lower.rotation=Quaternion.FromToRotation(end.position-lower.position,target-lower.position)*lower.rotation;
        }
        float Ground(GameSimulation g,float x,float feet)
        {float y=feet,best=25;foreach(var s in g.Solids)if(x>=s.x&&x<=s.x+s.w){float h=s.Height(x),d=Mathf.Abs(h-feet);if(d<best){best=d;y=h;}}return y;}
        public void Traveler(GameSimulation game)
        {
            var p=game.Player;var a=p.action;float size=p.h*.01f;
            float dt=previousTime<0?1f/60:Mathf.Clamp(game.Time-previousTime,0,.1f);previousTime=game.Time;
            if(lastBody!=p){lastBody=p;lastAttack=null;speed=runBlend=leanAngle=twistAngle=braking=bodyDrop=dropVelocity=0;wasMoving=false;planted[0]=planted[1]=false;settling[0]=settling[1]=1;trail.Clear();}
            int face=a!=null?a.facing:p.facing;
            bool roll=a!=null&&a.kind=="dodge",swing=a!=null&&a.kind=="swing";
            if(swing&&a!=lastAttack)attackRootX=p.Center*.01f;
            float rest=BodyPose.Traveler(p,game.Time).rest;
            runBlend=Smooth(runBlend,Mathf.Clamp01((Mathf.Abs(p.vx)-130)/210),10,dt);float run=runBlend;
            float death=game.Dead?SwordMotion.Ease(game.DeathTime/.85f):0;
            float hurt=p.stagger>0?Mathf.Sin(Mathf.Clamp01((.5f-p.stagger)/.5f)*Mathf.PI)*Mathf.Exp(-(.5f-p.stagger)*2):0;
            speed=Smooth(speed,Mathf.Abs(p.vx),15,dt);yaw=Mathf.MoveTowardsAngle(yaw,face*115,dt*850);
            float movement=Mathf.Clamp01(speed/130);
            float deceleration=dt>0?(lastSpeed-Mathf.Abs(p.vx))/dt:0;lastSpeed=Mathf.Abs(p.vx);
            braking=Smooth(braking,p.grounded&&!swing&&!roll?Mathf.Clamp01(deceleration/2100)*run:0,12,dt);
            root.localScale=Vector3.one*size;root.position=new Vector3(p.Center*.01f,-p.Feet*.01f,-.85f);root.rotation=Quaternion.Euler(0,yaw,0);model.localPosition=modelOffset;
            foreach(var pair in bones){pair.Value.localRotation=bind[pair.Key];pair.Value.localPosition=positions[pair.Key];}
            float cycle=p.phase*Mathf.PI*2;
            float load=p.grounded?Mathf.Abs(Mathf.Sin(cycle))*(.012f+run*.025f)*movement:0;
            float locomotionBend=p.grounded&&speed>14&&!swing?Mathf.Lerp(.055f,.09f,run):.015f;
            float crouch=SwordMotion.Compression(a);
            float landingCompression=p.land>0?Mathf.Sin(Mathf.Clamp01(p.land/.24f)*Mathf.PI)*.065f:0;
            float desiredDrop=roll?.18f:locomotionBend+rest*.15f+load+hurt*.055f+crouch+braking*.035f+death*.19f+landingCompression;
            bodyDrop=Mathf.SmoothDamp(bodyDrop,desiredDrop,ref dropVelocity,roll?.025f:.065f,10,Mathf.Max(.0001f,dt));
            Bone("hips").position+=Vector3.down*size*bodyDrop;
            float effort=swing?SwordMotion.Effort(a):0;
            Bone("hips").position+=Vector3.right*face*effort*.055f*size;
            leanAngle=Smooth(leanAngle,rest*45+run*12+effort*20-hurt*p.hurtDirection*face*28-braking*9+crouch*45,16,dt);
            twistAngle=Smooth(twistAngle,Mathf.Sin(cycle)*run*7+effort*(swing?SwordMotion.Get(a).twist:0),20,dt);
            Bone("hips").rotation=Quaternion.AngleAxis(twistAngle*.45f*face,Vector3.up)*Bone("hips").rotation;
            Tilt("spine",roll?55:leanAngle+death*30,face);
            Tilt("chest",roll?28:run*5+effort*8+death*20,face);Tilt("head",roll?30:-run*7+hurt*14+death*25,face);
            Bone("chest").rotation=Quaternion.AngleAxis(twistAngle*face,Vector3.up)*Bone("chest").rotation;
            Bone("head").rotation=Quaternion.AngleAxis(-twistAngle*.55f*face,Vector3.up)*Bone("head").rotation;
            bool moving=speed>14&&p.grounded&&!roll&&rest<.1f&&!swing&&p.stagger<=0&&!game.Dead;
            if((wasMoving&&!moving)||(lastAttack!=null&&!swing))for(int i=0;i<2;i++){settleStart[i]=lastFeet[i];settling[i]=0;}
            for(int side=0;side<2;side++)
            {
                string tag=side==0?"L":"R";var hip=Bone("thigh."+tag);var knee=Bone("shin."+tag);var foot=Bone("foot."+tag);Quaternion footOrientation=foot.rotation;
                float phase=Mathf.Repeat(p.phase+side*.5f,1),stance=Mathf.Lerp(.52f,.21f,run),stride=Mathf.Lerp(.50f,.56f,run)*size;
                Vector3 target=foot.position;
                if(roll){planted[side]=false;target=new Vector3(root.position.x+face*(side==0?.18f:-.12f)*size,root.position.y+.27f*size,hip.position.z);}
                else if(rest>.1f){planted[side]=false;target=new Vector3(root.position.x+face*(side==0?-.18f:.20f)*size,root.position.y+.06f*size,hip.position.z);}
                else if(!p.grounded){planted[side]=false;target=new Vector3(root.position.x+face*(side==0?.19f:-.20f)*size,root.position.y+(p.vy<0?(side==0?.28f:.14f):.10f)*size,hip.position.z);}
                else if(swing)
                {
                    float prepare=Mathf.Clamp01(a.time/SwordMotion.Get(a).windup),step=SwordMotion.Ease(prepare);
                    float footX=attackRootX+face*(side==0?-.20f:Mathf.Lerp(.12f,.32f,step))*size;
                    footX=Mathf.Clamp(footX,root.position.x-.43f*size,root.position.x+.43f*size);
                    target=new Vector3(footX,-Ground(game,footX*100,p.Feet)*.01f+.06f*size,hip.position.z);
                    if(side==1&&prepare<1)target.y+=Mathf.Sin(prepare*Mathf.PI)*.045f*size;
                    planted[side]=false;
                }
                else
                {
                    bool contact=!moving||phase<stance;
                    if(contact)
                    {
                        if(!moving)
                        {
                            // Finish the trailing step, then plant under the hips; do not retain a sprint split.
                            settling[side]=Mathf.Min(1,settling[side]+dt/(side==0?.20f:.30f));
                            Vector3 home=new Vector3(root.position.x+face*(side==0?-.12f:.12f)*size,0,hip.position.z);
                            plantedFoot[side]=Vector3.Lerp(settleStart[side],home,SwordMotion.Ease(settling[side]));
                        }
                        else if(!planted[side]||Mathf.Abs(plantedFoot[side].x-root.position.x)>size*.58f)
                        {
                            float step=moving?stride*.48f:(side==0?-.12f:.12f)*size;
                            plantedFoot[side]=new Vector3(root.position.x+face*step,0,hip.position.z);
                        }
                        planted[side]=true;target=plantedFoot[side];liftOff[side]=target;
                        target.y=-Ground(game,target.x*100,p.Feet)*.01f+.06f*size;
                        if(!moving&&settling[side]<1)target.y+=Mathf.Sin(settling[side]*Mathf.PI)*size*.035f;
                    }
                    else
                    {
                        float t=(phase-stance)/(1-stance);planted[side]=false;
                        Vector3 landing=new Vector3(root.position.x+face*stride*.48f,0,hip.position.z);
                        target=Vector3.Lerp(liftOff[side],landing,SwordMotion.Ease(t));
                        target.y=-Ground(game,target.x*100,p.Feet)*.01f+(.06f+Mathf.Sin(Mathf.PI*t)*Mathf.Lerp(.09f,.24f,run))*size;
                    }
                }
                lastFeet[side]=target;
                Reach(hip,knee,foot,target,hip.position+new Vector3(face*.4f,-.1f,0)*size);
                foot.rotation=footOrientation;
                if(swing&&p.grounded&&side==0)foot.rotation=Quaternion.AngleAxis(-face*Mathf.Max(0,effort)*18,Vector3.forward)*foot.rotation;
                if(moving&&phase>stance)foot.rotation=Quaternion.AngleAxis(face*20*Mathf.Sin((phase-stance)/(1-stance)*Mathf.PI),Vector3.forward)*foot.rotation;
                var shoulder=Bone("upperArm."+tag);var elbow=Bone("forearm."+tag);var hand=Bone("hand."+tag);
                Vector3 elbowTarget,handTarget;
                LocomotionArm(shoulder.position,root.forward,Vector3.Distance(shoulder.position,elbow.position),
                    Vector3.Distance(elbow.position,hand.position),cycle+side*Mathf.PI,Mathf.Clamp01(speed/180),run,out elbowTarget,out handTarget);
                if(roll)handTarget=new Vector3(root.position.x+face*.14f*size,root.position.y+.48f*size,shoulder.position.z);
                if(rest>.1f)handTarget=new Vector3(root.position.x+face*.17f*size,root.position.y+.24f*size,shoulder.position.z);
                if(hurt>0)handTarget=new Vector3(root.position.x+face*.10f*size,root.position.y+.66f*size,shoulder.position.z);
                if(roll||rest>.1f||hurt>0)elbowTarget=shoulder.position+new Vector3(-face*.13f,-.3f,0)*size;
                Reach(shoulder,elbow,hand,handTarget,elbowTarget);
            }
            wasMoving=moving;
            lastAttack=swing?a:null;
            bool equipped=!string.IsNullOrEmpty(game.State.equipped.sword);sword.gameObject.SetActive(equipped&&!roll&&rest<.3f);
            float angle=swing?SwordMotion.Angle(a):run>.1f?-.55f+Mathf.Sin(cycle)*.28f:.25f,reach=swing?SwordMotion.Get(a).reach:84;
            Vector3 direction=new Vector3(Mathf.Cos(angle)*face,-Mathf.Sin(angle),0);
            var strikeOrigin=SwordMotion.Origin(p);
            Vector3 origin=new Vector3(strikeOrigin.x*.01f,-strikeOrigin.y*.01f,-1.03f);
            sword.position=origin+direction*.18f;sword.rotation=Quaternion.FromToRotation(Vector3.up,direction);sword.localScale=new Vector3(.85f,(reach*.01f-.18f)/size,.85f);
            if(equipped&&!roll&&rest<.3f&&swing)
            {
                Vector3 grip=sword.TransformPoint(new Vector3(0,-.075f,0));
                Reach(Bone("upperArm.R"),Bone("forearm.R"),Bone("hand.R"),grip,Bone("upperArm.R").position+new Vector3(-face*.12f,-.20f,-.03f)*size);
                Reach(Bone("upperArm.L"),Bone("forearm.L"),Bone("hand.L"),grip-direction*.055f,Bone("upperArm.L").position+new Vector3(-face*.12f,-.17f,.03f)*size);
            }
            else if(equipped&&!roll&&rest<.3f)sword.position=Bone("hand.R").position+direction*.07f;
            bool charged=equipped&&!game.Dead&&(p.specialReady||(swing&&a.empowered));
            bladeProperties.SetColor("_Glow",charged?new Color(.06f,.46f,1.8f):game.State.equipped.sword=="rift-sword"?new Color(.025f,.10f,.22f):Color.black);bladeRenderer.SetPropertyBlock(bladeProperties);
            trail.startColor=charged?new Color(.15f,.65f,1,.9f):new Color(.78f,.88f,1,.68f);
            trail.endColor=charged?new Color(.04f,.20f,1,0):new Color(.8f,.9f,1,0);
            swordGlow.enabled=charged&&!roll&&rest<.3f;
            if(swordGlow.enabled)
            {
                var midpoint=sword.TransformPoint(Vector3.up*.48f);
                ArtLibrary.Place(swordGlow,midpoint.x*100,-midpoint.y*100,14,reach*.85f,angle*face+face*Mathf.PI/2);
                swordGlow.transform.position+=Vector3.back*1.08f;swordGlow.color=new Color(.08f,.48f,1,.32f+Mathf.Sin(game.Time*9)*.06f);
            }
            if(game.Story.Stage==ExileStage.Banishment)
            {
                sword.gameObject.SetActive(false);float t=game.Story.Clock;
                root.RotateAround(root.position+Vector3.up*.35f,Vector3.forward,-face*Mathf.Clamp01((t-.7f)/.5f)*24);
                root.localScale*=1-Mathf.Clamp01((t-4.2f)/1.3f)*.95f;
            }
            else if(game.Dead)
            {
                sword.gameObject.SetActive(false);
                root.RotateAround(new Vector3(root.position.x,root.position.y+.16f*size,root.position.z),Vector3.forward,-face*death*82);
            }
            else if(roll)
            {
                float progress=Mathf.Clamp01(a.time/GameSimulation.RollDuration),rotation=360*SwordMotion.Ease(progress);
                Vector3 pivot=new Vector3(root.position.x,root.position.y+.29f*size,root.position.z);
                root.RotateAround(pivot,Vector3.forward,-face*rotation);
            }
            bool perfect=roll&&a.perfectUsed;float glow=perfect?1:game.FocusRemaining>0?.4f:0;
            properties.SetColor("_Glow",new Color(.55f,.045f,1)*glow);properties.SetFloat("_Ward",game.State.equipped.armor=="cinder-armor"?1:0);foreach(var renderer in renderers)renderer.SetPropertyBlock(properties);
            for(int index=0;index<reviewSkins.Count;index++)
            {
                reviewSkins[index].BakeMesh(reviewMeshes[index],false);reviewRenderers[index].SetPropertyBlock(properties);
                var scale=reviewSkins[index].transform.lossyScale;
                reviewRenderers[index].transform.localScale=new Vector3(1/scale.x,1/scale.y,1/scale.z);
            }
            aura.enabled=perfect;if(perfect){ArtLibrary.Place(aura,p.Center,p.Feet-p.h*.29f,p.h*.95f,p.h*.8f);aura.color=new Color(.63f,.13f,1,.50f);aura.transform.position+=Vector3.back*1.1f;}
            ArtLibrary.Place(shadow,p.Center,p.Feet+1,p.w*(roll?1.6f:1.35f),7);shadow.color=new Color(0,0,0,p.grounded?.8f:.2f);
            trail.emitting=equipped&&SwordMotion.Active(a);if(dt==0)trail.emitting=false;
            if(roll||game.Dead||(!Application.isPlaying&&!trail.emitting))trail.Clear();
            UpdateCape(game,roll||game.Dead||game.Story.Active);
        }
        void UpdateCape(GameSimulation game,bool roll)
        {
            var nodes=game.Cape.Nodes;capeObject.SetActive(nodes!=null&&!roll);if(nodes==null||roll)return;
            Vector3 anchor=Vector3.Lerp(Bone("chest").position,Bone("head").position,.55f)+new Vector3(-game.Player.facing*.04f,0,.10f);
            float dx=anchor.x-nodes[0].x*.01f,dy=anchor.y+nodes[0].y*.01f;
            for(int row=0;row<9;row++)for(int col=0;col<5;col++)
            {var n=nodes[row];float u=(col-2)/2f,w=.08f+row*.011f;capeVertices[row*5+col]=new Vector3(n.x*.01f+dx+u*w*.55f,-n.y*.01f+dy,anchor.z+u*w*.8f+Mathf.Sin(game.Time*3-row*.7f+col)*row*.003f);}
            capeMesh.vertices=capeVertices;capeMesh.RecalculateNormals();capeMesh.RecalculateBounds();
        }
        public void Dispose()
        {foreach(var mesh in reviewMeshes)UnityEngine.Object.Destroy(mesh);UnityEngine.Object.Destroy(root.gameObject);UnityEngine.Object.Destroy(shadow.gameObject);UnityEngine.Object.Destroy(aura.gameObject);UnityEngine.Object.Destroy(swordGlow.gameObject);UnityEngine.Object.Destroy(capeObject);UnityEngine.Object.Destroy(capeMesh);UnityEngine.Object.Destroy(armor);UnityEngine.Object.Destroy(trailMaterial);}
    }
}
