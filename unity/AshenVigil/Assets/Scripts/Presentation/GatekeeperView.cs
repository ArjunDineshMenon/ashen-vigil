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
        readonly Material bone,flesh,voidMaterial,ember;
        readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
        readonly Tube[] limbs=new Tube[6];readonly Tube tail;
        readonly SpriteRenderer shadow,heart,ritual,castGlow;
        readonly LineRenderer sweep,aim,ring;
        readonly SpriteRenderer[] spells=new SpriteRenderer[24],cores=new SpriteRenderer[24],warnings=new SpriteRenderer[24];
        readonly Transform[] spikes=new Transform[24];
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
        {var m=new Material(Resources.Load<Shader>("VigilCharacter")){name=name};m.SetColor("_Color",color);m.SetColor("_Glow",glow);owned.Add(m);return m;}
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
            bone=Material("Fissured ivory",new Color(.38f,.285f,.23f),Color.black);
            flesh=Material("Ancient sinew",new Color(.19f,.025f,.032f),Color.black);
            voidMaterial=Material("Empty sockets",new Color(.012f,.008f,.015f),Color.black);
            ember=Material("Cursed core",new Color(.31f,.025f,.04f),new Color(.7f,.06f,.10f));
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
            Part(head,"Elongated cranium",geo.helmet,bone,new Vector3(0,.23f,0),new Vector3(.66f,1.02f,.64f));
            Part(head,"Empty throat",geo.plate,voidMaterial,new Vector3(.02f,-.20f,-.24f),new Vector3(.36f,.70f,.20f));
            for(int side=-1;side<=1;side+=2)
            {
                Part(head,"Eye hollow",geo.helmet,voidMaterial,new Vector3(side*.18f,.15f,-.32f),new Vector3(.19f,.28f,.10f));
                Part(head,"Coal within socket",geo.round,ember,new Vector3(side*.18f,.14f,-.38f),new Vector3(.025f,.045f,.045f));
                Tendril(head,bone,new Vector3(side*.29f,.16f,-.30f),new Vector3(side*.35f,-.04f,-.34f),new Vector3(side*.29f,-.24f,-.38f),new Vector3(side*.17f,-.30f,-.44f),.052f,.6f);
                Tendril(head,bone,new Vector3(side*.06f,.31f,-.33f),new Vector3(side*.16f,.35f,-.38f),new Vector3(side*.26f,.28f,-.35f),new Vector3(side*.31f,.23f,-.29f),.055f,.4f);
            }
            Part(head,"Nasal void",geo.blade,voidMaterial,new Vector3(0,-.12f,-.4f),new Vector3(5,.23f,2));
            jaw=CharacterGeometry.Joint(head,"Hanging jaw",new Vector3(0,-.28f,-.08f));
            Tendril(jaw,bone,new Vector3(-.26f,.10f,-.19f),new Vector3(-.32f,-.48f,-.39f),new Vector3(.30f,-.51f,-.39f),new Vector3(.26f,.10f,-.19f),.048f,.1f);
            for(int i=0;i<8;i++)
            {
                Part(head,"Upper fang",geo.blade,bone,new Vector3(-.18f+i*.051f,-.15f,-.40f),new Vector3(.9f,-.10f-i%3*.025f,.9f));
                Part(jaw,"Lower fang",geo.blade,bone,new Vector3(-.16f+i*.046f,-.33f,-.35f),new Vector3(.9f,.075f+i%3*.023f,.9f));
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
            for(int i=0;i<24;i++)
            {
                spells[i]=art.Create(root,"Spell glow","glow",211);cores[i]=art.Create(root,"Spell heart","flame-0",212);warnings[i]=art.Create(root,"Ground omen","glow",209);
                spikes[i]=CharacterGeometry.Joint(root,"Erupting bone",Vector3.zero);
                for(int k=0;k<3;k++)Part(spikes[i],"Splinter",geo.blade,bone,new Vector3((k-1)*.13f,0,0),new Vector3(5,k==1?1.3f:.85f,4));
            }
        }
        public void Update(GameSimulation game)
        {
            var boss=game.Boss;var body=boss.Body;float time=game.Time;
            bool visible=game.Player.Center>17000;
            root.gameObject.SetActive(visible);if(!visible)return;
            bool alive=!boss.Defeated||boss.DefeatTime<2.3f;creature.gameObject.SetActive(alive);
            gate.gameObject.SetActive(boss.Active);
            float death=boss.Defeated?Mathf.Clamp01(boss.DefeatTime/2.3f):0,anticipation=boss.Casting&&!boss.Recovering?Mathf.Sin(Mathf.Clamp01(boss.Clock/boss.Windup)*Mathf.PI*.5f):0;
            creature.position=new Vector3(body.Center*.01f,-BossEncounter.Floor*.01f-death*1.7f,-.5f);
            creature.localScale=new Vector3(body.facing*(1-death*.65f),1-death*.65f,1-death*.65f);
            chest.localRotation=Quaternion.Euler(0,-12,Mathf.Sin(time*.8f)*3+anticipation*7+death*45);
            head.localRotation=Quaternion.Euler(0,Mathf.Sin(time*.6f)*8,-anticipation*14);
            jaw.localRotation=Quaternion.Euler(20+anticipation*32+Mathf.Sin(time*2)*5,0,0);
            for(int i=0;i<6;i++)
            {
                float side=i<3?-1:1,index=i%3,phase=time*1.5f+i*1.9f,moving=Mathf.Abs(body.vx)>1?1:.12f;
                Vector3 start=new Vector3(side*.40f,1.2f+index*.30f,index==1?.25f:-.16f);
                Vector3 end=new Vector3(side*(1.12f+index*.50f)+Mathf.Sin(phase)*moving*.22f,.06f+Mathf.Max(0,Mathf.Cos(phase))*.27f*moving,-.24f+index*.15f);
                if(boss.Attacking&&boss.Spell==BossSpell.TentacleSweep&&i==5)end=new Vector3(Mathf.Abs(boss.Sweep().ex-body.Center)*.01f,.34f,-.5f);
                limbs[i].Shape(start,new Vector3(side*(1.4f+index*.22f),2.0f+anticipation*.55f,index*.15f),new Vector3(end.x*1.15f,.65f+Mathf.Sin(phase)*.14f,end.z),end);
            }
            tail.Shape(new Vector3(-.3f,1.35f,.2f),new Vector3(-2.3f,1.65f,.45f),new Vector3(-3.05f,2.8f+Mathf.Sin(time)*.16f,.3f),new Vector3(-2.8f+Mathf.Sin(time*.7f)*.18f,4.05f,.1f));
            shadow.enabled=heart.enabled=alive;ArtLibrary.Place(shadow,body.Center,BossEncounter.Floor+5,420,45);shadow.color=new Color(0,0,0,.8f*(1-death));
            ArtLibrary.Place(heart,body.Center,BossEncounter.Floor-173,160,175);heart.color=new Color(1,.08f,.13f,(.28f+anticipation*.16f)*(1-death));
            castGlow.enabled=boss.Casting&&!boss.Recovering;ArtLibrary.Place(castGlow,body.Center+body.facing*88,BossEncounter.Floor-150,80+anticipation*55,80+anticipation*55);castGlow.color=new Color(.58f,.15f,1,.38f+Mathf.Sin(time*6)*.12f);
            sweep.enabled=boss.Casting&&!boss.Recovering&&boss.Spell==BossSpell.TentacleSweep&&boss.Clock>boss.Windup-.6f;
            var strike=boss.Sweep();if(!boss.Attacking)strike.ex=strike.x+body.facing*330;
            sweep.startWidth=sweep.endWidth=boss.Attacking?.06f:.018f;
            sweep.SetPosition(0,ArtLibrary.Position(strike.x,strike.y));sweep.SetPosition(1,ArtLibrary.Position(strike.ex,strike.ey));
            aim.enabled=boss.Casting&&boss.Spell==BossSpell.CursedBolts&&boss.Clock<boss.Windup;
            aim.SetPosition(0,ArtLibrary.Position(body.Center+body.facing*88,BossEncounter.Floor-150));aim.SetPosition(1,ArtLibrary.Position(boss.TargetX,boss.TargetY));
            bool hunger=boss.Casting&&boss.Spell==BossSpell.HungerRitual&&!boss.Recovering;
            ritual.enabled=ring.enabled=hunger;
            ArtLibrary.Place(ritual,body.Center,BossEncounter.Floor-105,1040,300,time*.07f);ritual.color=new Color(.45f,.08f,.6f,.18f);
            for(int i=0;i<=64;i++){float a=i*Mathf.PI/32,r=135;ring.SetPosition(i,ArtLibrary.Position(body.Center+Mathf.Cos(a)*r,BossEncounter.Floor-10+Mathf.Sin(a)*r*.23f));}
            for(int i=0;i<24;i++)
            {
                var h=boss.Hazards[i];bool released=h.age>=h.delay;
                spells[i].enabled=cores[i].enabled=h.alive&&released&&h.kind!=HazardKind.Bone;
                warnings[i].enabled=h.alive&&h.kind!=HazardKind.Bolt;
                spikes[i].gameObject.SetActive(h.alive&&released&&h.kind==HazardKind.Bone);
                if(!h.alive)continue;
                var color=h.kind==HazardKind.Ember?new Color(1,.25f,.035f,.8f):new Color(.65f,.12f,1,.85f);
                ArtLibrary.Place(spells[i],h.x,h.y,h.radius*5,h.radius*5);spells[i].color=color;
                ArtLibrary.Place(cores[i],h.x,h.y,h.radius*2.5f,h.radius*3);cores[i].color=Color.white;
                ArtLibrary.Place(warnings[i],h.x,BossEncounter.Floor-3,h.radius*3.1f,16);warnings[i].color=new Color(1,.22f,.07f,.65f+.20f*Mathf.Sin(time*12));
                spikes[i].position=ArtLibrary.Position(h.x,BossEncounter.Floor);spikes[i].localScale=new Vector3(1,Mathf.Clamp01((h.age-h.delay)*16),1);
            }
        }
        public void Dispose(){UnityEngine.Object.Destroy(root.gameObject);foreach(var item in owned)UnityEngine.Object.Destroy(item);}
    }
}
