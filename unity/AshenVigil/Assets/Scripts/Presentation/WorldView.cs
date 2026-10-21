using System;
using System.Collections.Generic;
using UnityEngine;
using AshenVigil.Core;

namespace AshenVigil.Unity
{
    public sealed class WorldView : IDisposable
    {
        readonly ArtLibrary art;
        readonly GameSimulation game;
        readonly Transform root;
        readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
        readonly List<Conditional> conditions=new List<Conditional>();
        readonly List<Parallax> forest=new List<Parallax>();
        readonly List<Fire> fires=new List<Fire>();
        readonly List<SpriteRenderer> fog=new List<SpriteRenderer>();
        readonly SpriteRenderer sky;
        class Conditional {public GameObject go;public string flag,item,opened;public bool inverse;}
        class Parallax {public SpriteRenderer sprite;public float x,y,w,h,depth;}
        class Fire {public WorldObject data;public SpriteRenderer a,b,glow;public SpriteRenderer[] smoke,embers;}
        public WorldView(Transform parent,ArtLibrary art,GameSimulation game)
        {
            this.art=art;this.game=game;root=new GameObject("Graveyard · imported world").transform;root.SetParent(parent);
            sky=art.Create(root,"Moonlit sky","sky",-100);
            foreach(var s in game.World.platforms)Terrain(s);
            for(int x=-500;x<10000;x+=230)
            {
                float height=360+Noise(x)*260;
                var r=art.Create(root,"Distant woodland",x%3==0?"tree-narrow":"tree",-70);
                r.color=new Color(.22f,.3f,.35f,.7f);
                forest.Add(new Parallax{sprite=r,x=x,y=650,w=height*.8f,h=height,depth=.45f});
            }
            for(int x=8400;x<game.World.width+600;x+=1150)Prop("vaults",x,1480,1300,940,-65,x>22400?new Color(.48f,.29f,.24f,1):new Color(.48f,.55f,.6f,1));
            foreach(var o in game.World.objects)Object(o);
            foreach(var l in game.World.ladders)
            {
                var holder=new GameObject(l.id);holder.transform.SetParent(root);
                for(float y=l.top;y<l.bottom;y+=100)
                {var r=Prop(l.id=="ossuary-chain"?"chain":"ladder",l.x,Math.Min(l.bottom,y+100),l.id=="ossuary-chain"?15:34,Math.Min(100,l.bottom-y),30);r.transform.SetParent(holder.transform);}
                conditions.Add(new Conditional{go=holder,flag=l.flag,item=l.item});
            }
            for(int i=0;i<12;i++)fog.Add(art.Create(root,"Drifting mist "+i,"fog",i<7?-15:230));
        }
        static float Noise(float n){return Mathf.Repeat(Mathf.Sin(n*127.1f+311.7f)*43758.5453f,1);}
        SpriteRenderer Prop(string id,float x,float bottom,float width,float height,int order=20,Color? color=null)
        {var r=art.Create(root,id,id,order);ArtLibrary.Place(r,x,bottom-height/2,width,height);if(color.HasValue)r.color=color.Value;return r;}
        void Terrain(Surface s)
        {
            var go=new GameObject(s.id);go.transform.SetParent(root);
            var samples=new List<Point>();
            if(s.surface!=null&&s.surface.Length>0)samples.AddRange(s.surface);
            else{samples.Add(new Point(0,0));samples.Add(new Point(s.w,0));}
            var v=new Vector3[samples.Count*2];var uv=new Vector2[v.Length];var colors=new Color[v.Length];var triangles=new int[(samples.Count-1)*6];
            for(int i=0;i<samples.Count;i++)
            {
                float x=s.x+samples[i].x,y=s.y+samples[i].y;
                v[i*2]=ArtLibrary.Position(x,y);v[i*2+1]=ArtLibrary.Position(x,s.y+s.h);
                uv[i*2]=new Vector2(x/235,-y/235);uv[i*2+1]=new Vector2(x/235,-(s.y+s.h)/235);
                colors[i*2]=new Color(.72f,.76f,.72f,1);colors[i*2+1]=new Color(.28f,.34f,.36f,1);
                if(s.kind=="basalt"){colors[i*2]=new Color(.48f,.38f,.32f);colors[i*2+1]=new Color(.12f,.08f,.075f);}
                if(i==samples.Count-1)continue;int t=i*6,a=i*2;
                triangles[t]=a;triangles[t+1]=a+1;triangles[t+2]=a+2;triangles[t+3]=a+1;triangles[t+4]=a+3;triangles[t+5]=a+2;
            }
            var mesh=new Mesh{name=s.id};mesh.vertices=v;mesh.uv=uv;mesh.colors=colors;mesh.triangles=triangles;mesh.RecalculateBounds();owned.Add(mesh);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();
            var material=new Material(art.Material);material.mainTexture=art.Get(s.kind=="earth"?"earth-tile":"rock-tile").texture;
            material.mainTexture.wrapMode=TextureWrapMode.Repeat;owned.Add(material);renderer.sharedMaterial=material;renderer.sortingOrder=0;
            // Colliders expose the map to Unity tools; the tuned controller samples the same surfaces.
            var collider=go.AddComponent<PolygonCollider2D>();var path=new Vector2[samples.Count+2];
            for(int i=0;i<samples.Count;i++)path[i]=new Vector2(v[i*2].x,v[i*2].y);
            path[path.Length-2]=new Vector2((s.x+s.w)*.01f,-(s.y+s.h)*.01f);path[path.Length-1]=new Vector2(s.x*.01f,-(s.y+s.h)*.01f);
            collider.points=path;collider.isTrigger=true;
            var edge=new GameObject("Moss edge").AddComponent<LineRenderer>();edge.transform.SetParent(go.transform);
            edge.sharedMaterial=art.Material;edge.positionCount=samples.Count;edge.startWidth=edge.endWidth=.025f;edge.sortingOrder=2;
            edge.startColor=edge.endColor=new Color(.55f,.57f,.44f,.8f);
            for(int i=0;i<samples.Count;i++)edge.SetPosition(i,v[i*2]);
            if(!string.IsNullOrEmpty(s.flag))conditions.Add(new Conditional{go=go,flag=s.flag});
            for(float x=s.x+45;x<s.x+s.w-20;x+=135)
            {
                if(s.x>=22400)continue;
                float top=s.Height(x),h=32+Noise(x)*24;var grass=Prop("grass",x,top+4,85,h,25,new Color(.7f,.76f,.7f,.75f));grass.transform.SetParent(go.transform);
                if(s.kind=="earth"&&x<8400&&s.y<700&&Noise(x+8)>.4f)
                {var grave=Prop(Noise(x+1)>.5f?"grave":"cross",x+24,s.Height(x+24),45+Noise(x+3)*20,75+Noise(x+4)*45,-5);grave.transform.SetParent(go.transform);}
            }
        }
        void Object(WorldObject o)
        {
            SpriteRenderer r=null;float h=o.h>0?o.h:100;
            switch(o.type)
            {
                case "coffin":r=Prop(o.x>7000?"sarcophagus":"coffin",o.x,o.y,135,68);break;
                case "statue":r=Prop("statue",o.x,o.y,h*.46f,h,-3);break;
                case "arch":r=Prop("arch",o.x,o.y,o.w+95,o.h,-4);break;
                case "column":r=Prop("pillar",o.x,o.y,70,h,-3);break;
                case "great-column":r=Prop("pillar",o.x,o.y,160,h,-20);break;
                case "tower":r=Prop("tower",o.x,o.y,520,720,-25);break;
                case "chest":r=Prop("chest",o.x,o.y,61,42,40);conditions.Add(new Conditional{go=r.gameObject,opened=o.id,inverse=true});break;
                case "inscription":r=Prop("grave",o.x,o.y,37,67,15);break;
                case "standard":r=Prop("banner",o.x,o.y,75,180,15);break;
                case "corpse":r=Prop("bones",o.x,o.y,85,27,15);break;
                case "bones":r=Prop("bones",o.x,o.y,o.w,65,15);break;
                case "door":r=Prop("iron-gate",o.x,o.y,160,260,35);conditions.Add(new Conditional{go=r.gameObject,flag="dungeon-open",inverse=true});break;
                case "seal":r=Prop("sealed-door",o.x,o.y,620,780,-10);conditions.Add(new Conditional{go=r.gameObject,flag=BossEncounter.RoadFlag,inverse=true});break;
                case "sanctuary":r=Prop("burial-bay",o.x,o.y,430,430,-20);break;
                case "bell":case "furnace-bell":r=Prop("bell",o.x,o.y-65,78,96,20);break;
                case "lever":r=Prop("solid",o.x,o.y-8,9,40,40,new Color(.6f,.46f,.25f));r.transform.rotation=Quaternion.Euler(0,0,-30);break;
                case "key":
                    Prop("pedestal",o.x,o.y,60,56);r=Prop("solid",o.x,o.y-62,6,24,40,new Color(.9f,.7f,.3f));
                    conditions.Add(new Conditional{go=r.gameObject,item="dungeon-key",inverse=true});break;
                case "flame":case "torch":case "hanging-lantern":
                    if(o.type=="torch")Prop("sconce",o.x,o.y,42,72,20);
                    if(o.type=="hanging-lantern")Prop("lantern",o.x,o.y,48,100,20);
                    AddFire(o);break;
            }
            if(r!=null)r.name=o.id;
        }
        void AddFire(WorldObject o)
        {
            var f=new Fire{data=o,a=art.Create(root,o.id+" flame","flame-0",100),b=art.Create(root,o.id+" blend","flame-1",101),glow=art.Create(root,o.id+" light","glow",90),smoke=new SpriteRenderer[6],embers=new SpriteRenderer[12]};
            for(int i=0;i<f.smoke.Length;i++)f.smoke[i]=art.Create(root,"Smoke","fog",95);
            for(int i=0;i<f.embers.Length;i++)f.embers[i]=art.Create(root,"Ember","solid",102);
            if(o.type=="flame")Prop("rubble",o.x,o.y+6,65,18,40);
            fires.Add(f);
        }
        public void Update(float cx,float cy,float viewWidth,float time,bool low)
        {
            ArtLibrary.Place(sky,cx,cy-90,viewWidth+160,1000);
            sky.color=cx<8300?Color.white:new Color(.13f,.17f,.2f,1);
            foreach(var p in forest)
            {
                float x=p.x+cx*(1-p.depth),y=p.y+(cy-360)*.35f;
                p.sprite.enabled=cx<8600&&Math.Abs(x-cx)<viewWidth*.5f+p.w;
                if(p.sprite.enabled)ArtLibrary.Place(p.sprite,x,y-p.h/2,p.w,p.h);
            }
            foreach(var c in conditions)
            {
                bool active=(string.IsNullOrEmpty(c.flag)||game.State.flags.Contains(c.flag))&&(string.IsNullOrEmpty(c.item)||game.State.inventory.Contains(c.item))&&(string.IsNullOrEmpty(c.opened)||game.State.opened.Contains(c.opened));
                c.go.SetActive(c.inverse?!active:active);
            }
            for(int i=0;i<fog.Count;i++)
            {
                var r=fog[i];r.enabled=!low||i<5;if(!r.enabled)continue;
                float x=cx+Mathf.Repeat(i*211+time*(i%2==0?8:-5)-cx*.16f,viewWidth+700)-(viewWidth+700)/2;
                ArtLibrary.Place(r,x,cy+90+(i%3)*100,640,120+i%3*25);r.color=new Color(.7f,.8f,.87f,i<7?.17f:.075f);
                if(cx>22400)r.color=new Color(.65f,.27f,.13f,i<7?.13f:.055f);
            }
            foreach(var f in fires)
            {
                var o=f.data;bool visible=Math.Abs(o.x-cx)<viewWidth*.5f+200&&Math.Abs(o.y-cy)<650;
                f.a.enabled=f.b.enabled=f.glow.enabled=visible;
                float frame=time*5.1f+o.x*.017f,blend=Mathf.Repeat(frame,1),h=o.type=="flame"?61:35;
                if(visible)
                {
                    f.a.sprite=art.Get("flame-"+((int)frame%4));f.b.sprite=art.Get("flame-"+(((int)frame+1)%4));
                    h*=1+Mathf.Sin(time*8.7f)*.055f;
                    ArtLibrary.Place(f.a,o.x,o.y-h/2-4,h*.95f,h);ArtLibrary.Place(f.b,o.x+Mathf.Sin(time*6)*2,o.y-h/2-4,h*.95f,h);
                    f.a.color=new Color(1,1,1,1-blend);f.b.color=new Color(1,1,1,blend);
                    ArtLibrary.Place(f.glow,o.x,o.y-40,300,260);f.glow.color=new Color(1,.9f,.7f,.46f+Mathf.Sin(time*13)*.05f);
                }
                for(int i=0;i<f.smoke.Length;i++)
                {
                    var r=f.smoke[i];r.enabled=visible&&(!low||i<2);if(!r.enabled)continue;
                    float age=Mathf.Repeat(time*.12f+i*.17f,1);ArtLibrary.Place(r,o.x+Mathf.Sin(time*.6f-i)*age*20,o.y-50-age*150,30+age*95,30+age*70);r.color=new Color(.3f,.35f,.4f,Mathf.Sin(age*Mathf.PI)*.12f);
                }
                for(int i=0;i<f.embers.Length;i++)
                {
                    var r=f.embers[i];r.enabled=visible&&(!low||i<4);if(!r.enabled)continue;
                    float age=Mathf.Repeat(time*(.3f+Noise(i)*.15f)+Noise(i+20),1);
                    ArtLibrary.Place(r,o.x+(Noise(i)-.5f)*25+Mathf.Sin(age*6+i)*age*17,o.y-12-age*124,1,2);
                    r.color=new Color(1,.5f,.15f,Mathf.Sin(age*Mathf.PI));
                }
            }
        }
        public void Dispose(){foreach(var o in owned)UnityEngine.Object.Destroy(o);UnityEngine.Object.Destroy(root.gameObject);}
    }
}
