using System;
using System.Collections.Generic;
using UnityEngine;
using AshenVigil.Core;

namespace AshenVigil.Unity
{
    [Serializable] public class SpriteEntry { public string id,sheet; public int[] rect; }
    [Serializable] public class SpriteManifest { public SpriteEntry[] sprites; }
    public sealed class ArtLibrary : IDisposable
    {
        readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
        readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
        public readonly Material Material;
        public ArtLibrary()
        {
            var shader=Resources.Load<Shader>("VigilSprite");
            if(shader==null)throw new InvalidOperationException("The VigilSprite shader is missing.");
            Material=new Material(shader);owned.Add(Material);
            var manifest=JsonUtility.FromJson<SpriteManifest>(Resources.Load<TextAsset>("World/sprites").text);
            foreach(var s in manifest.sprites)
            {
                var texture=Resources.Load<Texture2D>("Art/"+s.sheet);
                int[] r=s.rect;Add(s.id,texture,new Rect(r[0],texture.height-r[1]-r[3],r[2],r[3]));
            }
            foreach(var name in new[]{"sky","vaults","concept-no-castles","earth-tile","rock-tile"})
            {var t=Resources.Load<Texture2D>("Art/"+name);Add(name,t,new Rect(0,0,t.width,t.height));}
            var flames=Resources.Load<Texture2D>("Art/flames");
            for(int i=0;i<4;i++)Add("flame-"+i,flames,new Rect(i%2*flames.width/2,(1-i/2)*flames.height/2,flames.width/2,flames.height/2));
            var fog=new Texture2D(128,64,TextureFormat.RGBA32,false);fog.wrapMode=TextureWrapMode.Clamp;
            var pixels=new Color[128*64];
            for(int y=0;y<64;y++)for(int x=0;x<128;x++)
            {float u=(x-63.5f)/64,v=(y-31.5f)/32,fade=Mathf.Pow(Mathf.Clamp01(1-u*u-v*v),2);pixels[y*128+x]=new Color(.64f,.72f,.76f,fade*(.35f+.65f*Mathf.PerlinNoise(x*.05f,y*.06f)));}
            fog.SetPixels(pixels);fog.Apply();owned.Add(fog);Add("fog",fog,new Rect(0,0,128,64));
            var light=new Texture2D(64,64,TextureFormat.RGBA32,false);var glow=new Color[4096];
            for(int y=0;y<64;y++)for(int x=0;x<64;x++){float d=Vector2.Distance(new Vector2(x,y),new Vector2(31.5f,31.5f))/32;glow[y*64+x]=new Color(1,.56f,.2f,Mathf.Pow(Mathf.Clamp01(1-d),3));}
            light.SetPixels(glow);light.Apply();owned.Add(light);Add("glow",light,new Rect(0,0,64,64));
            Add("solid",Texture2D.whiteTexture,new Rect(0,0,1,1));
        }
        void Add(string id,Texture2D t,Rect rect)
        {var sprite=Sprite.Create(t,rect,new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);sprites[id]=sprite;owned.Add(sprite);}
        public Sprite Get(string id)
        {
            Sprite sprite;if(sprites.TryGetValue(id,out sprite))return sprite;
            throw new InvalidOperationException("Missing sprite: "+id);
        }
        public Sprite Slice(string id,int index,int count)
        {
            string key=id+":"+index+":"+count;Sprite result;if(sprites.TryGetValue(key,out result))return result;
            var s=Get(id);var r=s.rect;float h=r.height/count;
            Add(key,s.texture,new Rect(r.x,r.y+r.height-h*(index+1),r.width,h));return Get(key);
        }
        public SpriteRenderer Create(Transform root,string name,string id,int order)
        {
            var go=new GameObject(name);go.transform.SetParent(root,false);var r=go.AddComponent<SpriteRenderer>();
            r.sharedMaterial=Material;r.sprite=Get(id);r.sortingOrder=order;return r;
        }
        public static Vector3 Position(float x,float y){return new Vector3(x*.01f,-y*.01f,0);}
        public static void Place(SpriteRenderer r,float x,float y,float w,float h,float rotation=0,int facing=1)
        {
            r.transform.position=Position(x,y);r.transform.rotation=Quaternion.Euler(0,0,-rotation*Mathf.Rad2Deg);
            r.transform.localScale=new Vector3(w/r.sprite.rect.width*facing,h/r.sprite.rect.height,1);
        }
        public void Dispose(){foreach(var o in owned)UnityEngine.Object.Destroy(o);}
    }
}
