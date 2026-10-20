using System;
using System.Collections.Generic;
using UnityEngine;
using AshenVigil.Core;

namespace AshenVigil.Unity
{
    // Original articulated ossuary creature: open ribs, split skull and tapered living tendrils.
    public sealed class GatekeeperView : IDisposable
    {
        readonly Transform root,creature,chest,head,jaw,gate;
        readonly CharacterGeometry geo;
        readonly ArtLibrary art;
        readonly Material bone,flesh,voidMaterial,ember,skullBone,meteorStone;
        readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
        readonly Tube[] limbs=new Tube[6];readonly Tube tail;
        readonly SpriteRenderer shadow,heart,ritual,castGlow;
        readonly LineRenderer sweep,aim,ring;
        readonly SpriteRenderer[] spells=new SpriteRenderer[64],cores=new SpriteRenderer[64],streaks=new SpriteRenderer[64],particles=new SpriteRenderer[96];
        readonly Transform[] spikes=new Transform[64],meteors=new Transform[64];
        sealed class Tube
        {
            public Mesh mesh;public Vector3[] vertices;public Vector2[] uv;
            public int count;public float radius;public Transform transform;
            public Tube(Transform parent,Material material,int count,float radius,List<UnityEngine.Object> owned)
            {
                this.count=count;this.radius=radius;transform=CharacterGeometry.Joint(parent,"Carved living bone",Vector3.zero);
                mesh=new Mesh();mesh.MarkDynamic();owned.Add(mesh);vertices=new Vector3[(count+1)*9];uv=new Vector2[vertices.Length];var triangles=new int[count*8*6];
                for(int i=0;i<=count;i++)for(int s=0;s<=8;s++)
                {
                    int k=i*9+s;uv[k]=new Vector2(s/8f,i/(float)count);
                    if(i<count&&s<8){int t=(i*8+s)*6;triangles[t]=k;triangles[t+1]=k+9;triangles[t+2]=k+1;triangles[t+3]=k+1;triangles[t+4]=k+9;triangles[t+5]=k+10;}
                }
                mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=triangles;
                transform.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=transform.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.sortingOrder=170;
            }
            static Vector3 Curve(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float t)
            {float u=1-t;return u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*d;}
            public void Shape(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float taper=1)
            {
                for(int i=0;i<=count;i++)
                {
                    float t=i/(float)count;Vector3 center=Curve(a,b,c,d,t),tangent=(Curve(a,b,c,d,Mathf.Min(1,t+.01f))-Curve(a,b,c,d,Mathf.Max(0,t-.01f))).normalized;
                    Vector3 side=Vector3.Cross(tangent,Vector3.forward).normalized;if(side.sqrMagnitude<.1f)side=Vector3.right;Vector3 normal=Vector3.Cross(tangent,side);
                    float r=radius*Mathf.Lerp(1,.025f,Mathf.Pow(t,1.2f)*taper)*(1+.085f*Mathf.Sin(t*67));
                    for(int s=0;s<=8;s++){float angle=s*Mathf.PI/4;vertices[i*9+s]=center+r*(side*Mathf.Cos(angle)+normal*Mathf.Sin(angle));}
                }
                mesh.vertices=vertices;mesh.RecalculateNormals();mesh.RecalculateBounds();
            }
        }
        Material Material(string name,Color color,Color glow)
        {var m=new Material(Resources.Load<Shader>("VigilGatekeeper")){name=name};m.SetColor("_Color",color);m.SetColor("_Glow",glow);m.SetFloat("_Flesh",name=="Ancient sinew"?1:0);owned.Add(m);return m;}
        void Part(Transform parent,string name,Mesh mesh,Material material,Vector3 position,Vector3 scale)
        {geo.Part(parent,name,mesh,material,position,scale).sortingOrder=170;}
        Tube Tendril(Transform parent,Material material,Vector3 a,Vector3 b,Vector3 c,Vector3 d,float radius,float taper=1)
        {var tube=new Tube(parent,material,24,radius,owned);tube.Shape(a,b,c,d,taper);return tube;}
        LineRenderer Line(string name,Color color,float width,int count)
        {
            var line=new GameObject(name).AddComponent<LineRenderer>();line.transform.SetParent(root,false);line.sharedMaterial=art.Material;line.positionCount=count;
            line.startWidth=line.endWidth=width;line.startColor=line.endColor=color;line.sortingOrder=210;return line;
        }
        public GatekeeperView(Transform parent,CharacterGeometry geometry,ArtLibrary library)
        {
            geo=geometry;art=library;root=CharacterGeometry.Joint(parent,"Gatekeeper encounter",Vector3.zero);
            creature=CharacterGeometry.Joint(root,"The Ossuary Gatekeeper",Vector3.zero);
            bone=Material("Fissured ivory",new Color(.56f,.32f,.24f),Color.black);
            flesh=Material("Ancient sinew",new Color(.22f,.035f,.045f),Color.black);
            voidMaterial=Material("Empty sockets",new Color(.012f,.008f,.015f),Color.black);
            ember=Material("Cursed core",new Color(.31f,.025f,.04f),new Color(.7f,.06f,.10f));
            skullBone=Material("Excavated cranial bone",new Color(.95f,.82f,.65f),Color.black);
            skullBone.SetFloat("_Ivory",1);
            skullBone.SetTexture("_Cavity",Resources.Load<Texture2D>("Characters/Gatekeeper/GatekeeperCavity"));
            meteorStone=Material("Molten black stone",new Color(.08f,.035f,.025f),Color.black);
            meteorStone.SetFloat("_Molten",1);
            chest=CharacterGeometry.Joint(creature,"Breathing rib vault",new Vector3(0,1.55f,0));
            Part(chest,"Withered core",geo.plate,flesh,new Vector3(0,.17f,.08f),new Vector3(.34f,1.45f,.33f));
            for(int i=0;i<9;i++)
            {
                float y=-.50f+i*.145f;
                Part(chest,"Vertebra",geo.plate,bone,new Vector3(-.19f,y,.24f),new Vector3(.37f,.13f,.33f));
                for(int side=-1;side<=1;side+=2)
                {
                    float spread=.36f+Mathf.Sin(i/9f*Mathf.PI)*.25f;
                    Tendril(chest,bone,new Vector3(-.12f,y,.20f),new Vector3(side*spread,y+.14f,-.04f),new Vector3(side*spread,y-.03f,-.43f),new Vector3(side*.09f,y-.17f,-.42f),.050f,.45f);
                }
            }
            head=CharacterGeometry.Joint(chest,"Split skull",new Vector3(.22f,.97f,-.05f));
            var skullAsset=Resources.Load<GameObject>("Characters/Gatekeeper/GatekeeperSkull");
            if(skullAsset==null)throw new InvalidOperationException("The sculpted Gatekeeper skull is missing");
            var skull=UnityEngine.Object.Instantiate(skullAsset,head,false);skull.name="Carved ossuary skull";
            jaw=CharacterGeometry.Joint(head,"Jaw hinge",new Vector3(0,-.17f,.02f));
            foreach(var renderer in skull.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.sharedMaterial=renderer.name.StartsWith("Eye")?ember:renderer.name.StartsWith("Cranium")?skullBone:bone;renderer.sortingOrder=170;
                if(renderer.name.StartsWith("Mandible"))renderer.transform.SetParent(jaw,true);
            }
            for(int i=0;i<6;i++)limbs[i]=new Tube(creature,i%2==0?bone:flesh,32,.16f,owned);
            tail=new Tube(creature,flesh,40,.24f,owned);
            for(int i=0;i<8;i++)
                Tendril(chest,bone,new Vector3(-.25f,-.45f+i*.19f,.24f),new Vector3(-.65f,-.25f+i*.19f,.34f),new Vector3(-.78f,-.15f+i*.19f,.36f),new Vector3(-.91f,i*.19f,.40f),.085f);
            shadow=art.Create(root,"Gatekeeper shadow","fog",135);heart=art.Create(root,"Heartlight","glow",173);castGlow=art.Create(root,"Gathered curse","glow",200);ritual=art.Create(root,"Hunger veil","fog",190);
            sweep=Line("Sweeping limb contact",new Color(.9f,.16f,.31f,.8f),.07f,2);
            aim=Line("Committed curse aim",new Color(.67f,.27f,.92f,.5f),.018f,2);
            ring=Line("Ritual circumference",new Color(.7f,.12f,.6f,.65f),.025f,65);
            gate=CharacterGeometry.Joint(root,"Sealed arena portcullis",new Vector3(BossEncounter.Left*.01f,-BossEncounter.Floor*.01f,-.8f));
            for(int i=-2;i<=2;i++){Part(gate,"Black iron bar",geo.plate,geo.dark,new Vector3(i*.13f,2.5f,0),new Vector3(.055f,5,.08f));Part(gate,"Barb",geo.blade,bone,new Vector3(i*.13f,0,0),new Vector3(2,.35f,2));}
            for(int i=0;i<64;i++)
            {
                spells[i]=art.Create(root,"Spell glow","glow",211);cores[i]=art.Create(root,"Spell heart","flame-0",212);streaks[i]=art.Create(root,"Hot wake","glow",210);
                spikes[i]=CharacterGeometry.Joint(root,"Erupting bone",Vector3.zero);
                for(int k=0;k<3;k++)Part(spikes[i],"Splinter",geo.blade,bone,new Vector3((k-1)*.18f,0,0),new Vector3(6,k==1?2.1f:1.55f,5));
                meteors[i]=CharacterGeometry.Joint(root,"Falling black star",Vector3.zero);
                Part(meteors[i],"Charred core",geo.helmet,meteorStone,Vector3.zero,Vector3.one);
            }
            for(int i=0;i<particles.Length;i++)particles[i]=art.Create(root,"Dissolving soul fragment","glow",225);
        }
        public void Update(GameSimulation game)
        {
            var boss=game.Boss;var body=boss.Body;float time=game.Time;
            bool visible=game.Player.Center>17000&&game.Player.Center<20740;
            root.gameObject.SetActive(visible);if(!visible)return;
            bool alive=!boss.Defeated||boss.DefeatTime<1.4f;creature.gameObject.SetActive(alive);
            gate.gameObject.SetActive(boss.Active);
            float death=boss.Defeated?Mathf.Clamp01((boss.DefeatTime-.25f)/1.1f):0;
            float rage=boss.Enraged?1:boss.Transforming?SwordMotion.Ease(boss.TransformTime/BossEncounter.TransformationDuration):0;
            float anticipation=boss.Casting&&!boss.Recovering?Mathf.Sin(Mathf.Clamp01(boss.Clock/boss.Windup)*Mathf.PI*.5f):0;
            float scale=1.14f+rage*.22f;
            creature.position=new Vector3(body.Center*.01f,-body.Feet*.01f-boss.LandingCompression*.20f,-.5f);
            creature.localScale=new Vector3(body.facing*scale,scale,scale);
            chest.localRotation=Quaternion.Euler(0,-18,Mathf.Sin(time*.8f)*2+anticipation*9-boss.LandingCompression*16);
            head.localRotation=Quaternion.Euler(0,-22+Mathf.Sin(time*.6f)*5,-anticipation*10);
            jaw.localRotation=Quaternion.Euler(-8-anticipation*24-rage*8,0,0);
            bone.SetFloat("_Dissolve",death);flesh.SetFloat("_Dissolve",death);ember.SetFloat("_Dissolve",death);
            skullBone.SetFloat("_Dissolve",death);skullBone.SetColor("_Glow",new Color(.35f,.01f,.06f)*rage);
            bone.SetColor("_Glow",new Color(.65f,.015f,.12f)*rage*.6f);flesh.SetColor("_Glow",new Color(.7f,.02f,.20f)*(rage*.8f+(boss.Transforming?.3f:0)));
            for(int i=0;i<6;i++)
            {
                float side=i<3?-1:1,index=i%3,phase=time*1.5f+i*1.9f,moving=Mathf.Abs(body.vx)>1?1:.12f;
                Vector3 start=new Vector3(side*.40f,1.2f+index*.30f,index==1?.25f:-.16f);
                Vector3 end=new Vector3(side*(1.12f+index*.50f)+Mathf.Sin(phase)*moving*.22f,.06f+Mathf.Max(0,Mathf.Cos(phase))*.27f*moving,-.24f+index*.15f);
                if(boss.Jumping)end.y+=.6f+index*.12f;
                if(boss.Attacking&&boss.Spell==BossSpell.TentacleSweep&&i==5)end=new Vector3(Mathf.Abs(boss.Sweep().ex-body.Center)*.01f/scale,.40f/scale,-.5f);
                if(boss.Attacking&&boss.Spell==BossSpell.Repulse)end=new Vector3(side*(2.2f+index*.55f),.65f,-.5f);
                if(game.Story.Stage==ExileStage.Banishment&&i>=4&&game.Story.Clock>.7f)
                    end=creature.InverseTransformPoint(new Vector3((game.Player.Center+(i==4?24:-15))*.01f,-(game.Player.y+32)*.01f,-.9f));
                limbs[i].Shape(start,new Vector3(side*(1.4f+index*.22f),2.0f+anticipation*.55f,index*.15f),new Vector3(end.x*1.15f,.65f+Mathf.Sin(phase)*.14f,end.z),end);
            }
            tail.Shape(new Vector3(-.3f,1.35f,.2f),new Vector3(-2.3f,1.65f,.45f),new Vector3(-3.05f,2.8f+Mathf.Sin(time)*.16f,.3f),new Vector3(-2.8f+Mathf.Sin(time*.7f)*.18f,4.05f,.1f));
            shadow.enabled=heart.enabled=alive;ArtLibrary.Place(shadow,body.Center,BossEncounter.Floor+5,470,45);shadow.color=new Color(0,0,0,.8f*(1-death));
            ArtLibrary.Place(heart,body.Center,body.Feet-190*scale,190,215);heart.color=new Color(1,.08f,.13f,(.20f+rage*.2f)*(1-death));
            castGlow.enabled=boss.Attacking||boss.Transforming||(boss.Defeated&&boss.DefeatTime<1);
            float flash=boss.Transforming?boss.TransformTime/BossEncounter.TransformationDuration:boss.Defeated?Mathf.Clamp01(boss.DefeatTime*3):1;
            ArtLibrary.Place(castGlow,body.Center,body.Feet-175,180+flash*300,180+flash*300);castGlow.color=new Color(.9f,.22f,.6f,.35f+flash*.3f);
            sweep.enabled=boss.Attacking&&boss.Spell==BossSpell.TentacleSweep;
            var strike=boss.Sweep();sweep.startWidth=sweep.endWidth=.10f;
            sweep.SetPosition(0,ArtLibrary.Position(strike.x,strike.y));sweep.SetPosition(1,ArtLibrary.Position(strike.ex,strike.ey));
            aim.enabled=false;
            aim.SetPosition(0,ArtLibrary.Position(body.Center+body.facing*88,BossEncounter.Floor-150));aim.SetPosition(1,ArtLibrary.Position(boss.TargetX,boss.TargetY));
            bool hunger=boss.Attacking&&boss.Spell==BossSpell.HungerRitual;
            ritual.enabled=ring.enabled=hunger;
            ArtLibrary.Place(ritual,body.Center,BossEncounter.Floor-105,1040,300,time*.07f);ritual.color=new Color(.45f,.08f,.6f,.18f);
            ring.enabled=false; // No floor markers or pre-attack indication.
            for(int i=0;i<64;i++)
            {
                var h=boss.Hazards[i];bool released=h.age>=h.delay;
                spells[i].enabled=cores[i].enabled=h.alive&&released&&h.kind!=HazardKind.Bone;
                streaks[i].enabled=h.alive&&released&&h.kind==HazardKind.Ember&&!h.impact;
                meteors[i].gameObject.SetActive(h.alive&&released&&h.kind==HazardKind.Ember&&!h.impact);
                spikes[i].gameObject.SetActive(h.alive&&released&&h.kind==HazardKind.Bone);
                if(!h.alive)continue;
                var color=h.kind==HazardKind.Ember?new Color(1,.25f,.035f,.8f):new Color(.65f,.12f,1,.85f);
                bool ground=h.impact||h.kind==HazardKind.Shockwave;
                float fade=h.impact?1-h.age/h.life:1;
                ArtLibrary.Place(spells[i],h.x,h.y,h.radius*(ground?3:4),h.radius*(ground?1.25f:4));spells[i].color=new Color(color.r,color.g,color.b,.85f*fade);
                ArtLibrary.Place(cores[i],h.x,h.y,h.radius*(ground?2.5f:1.5f),h.radius*(ground?1.4f:1.9f));cores[i].color=new Color(1,.8f,.6f,fade);
                ArtLibrary.Place(streaks[i],h.x-h.vx*.12f,h.y-h.vy*.18f,h.radius*1.8f,h.radius*5);streaks[i].color=new Color(1,.20f,.035f,.65f);
                meteors[i].position=ArtLibrary.Position(h.x,h.y)+Vector3.back*.5f;meteors[i].localScale=Vector3.one*h.radius*.016f;
                meteors[i].rotation=Quaternion.Euler(time*95+i*17,time*60+i*41,time*70);
                spikes[i].position=ArtLibrary.Position(h.x,BossEncounter.Floor);spikes[i].localScale=new Vector3(1,Mathf.Clamp01((h.age-h.delay)*16),1);
            }
            bool burst=boss.Defeated&&boss.DefeatTime>.25f&&boss.DefeatTime<4;
            for(int i=0;i<particles.Length;i++)
            {
                var particle=particles[i];particle.enabled=burst||boss.Transforming||hunger||(boss.Enraged&&i<18&&boss.Active);if(!particle.enabled)continue;
                float seed=Mathf.Repeat(Mathf.Sin(i*127.1f+31)*43758.5453f,1),angle=i*2.39996f,age=burst?boss.DefeatTime-.25f:Mathf.Repeat(time*.38f+i*.071f,1);
                float radius=burst?age*(110+seed*210):Mathf.Pow(1-age,1.6f)*(boss.Transforming?630:500);
                float x=body.Center+Mathf.Cos(angle+(!burst?time:0))*radius;
                float y=burst?body.Feet-180+Mathf.Sin(angle)*radius-age*95+age*age*25:body.Feet-190+Mathf.Sin(angle+time)*radius*.62f;
                float alpha=burst?Mathf.Clamp01(1-age/3.6f):Mathf.Sin(age*Mathf.PI);
                float size=burst?6+seed*13:5+seed*9;
                ArtLibrary.Place(particle,x,y,size,size*(burst?1.5f:2.5f));particle.color=burst?new Color(1,.34f,.12f,alpha):new Color(.6f,.2f,1,alpha*.9f);
            }
        }
        public void Dispose(){UnityEngine.Object.Destroy(root.gameObject);foreach(var item in owned)UnityEngine.Object.Destroy(item);}
    }
}
