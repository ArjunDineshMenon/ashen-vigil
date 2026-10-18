using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshenVigil.Unity
{
    // Solid, UV-mapped meshes shared by articulated characters. No billboard body parts.
    public sealed class CharacterGeometry : IDisposable
    {
        readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
        public readonly Mesh round,plate,helmet,blade,cloth;
        public readonly Material steel,edge,mail,leather,cape,skin,bone,eye,dark,rust,wood;
        public CharacterGeometry()
        {
            round=Lathe("Rounded volume",new[]{0f,.08f,.22f,.5f,.78f,.92f,1f},new[]{.01f,.55f,.85f,1f,.85f,.55f,.01f},20);
            plate=Lathe("Forged plate",new[]{0f,.15f,.4f,.7f,.88f,1f},new[]{.62f,.72f,.9f,1f,.92f,.66f},20);
            helmet=Lathe("Bascinet",new[]{0f,.12f,.4f,.64f,.84f,.96f,1f},new[]{.72f,.9f,1f,.93f,.73f,.38f,.04f},24);
            blade=Blade();cloth=Panel();
            steel=Material("Tempered silver",new Color(.32f,.35f,.37f),.86f);
            edge=Material("Raised armor edges",new Color(.43f,.43f,.39f),.90f);
            mail=Material("Interlocking chainmail",new Color(.27f,.31f,.35f),.72f,1);
            leather=Material("Worn oxblood leather",new Color(.15f,.075f,.045f));
            cape=Material("Weathered crimson wool",new Color(.24f,.025f,.033f));
            skin=Material("Ashen dead flesh",new Color(.25f,.28f,.225f));
            bone=Material("Exposed old bone",new Color(.43f,.42f,.355f));
            eye=Material("Ember eyes",new Color(.75f,.22f,.025f));eye.SetColor("_Glow",new Color(1,.29f,.03f));
            dark=Material("Hollow shadows",new Color(.025f,.019f,.015f));
            rust=Material("Corroded iron",new Color(.29f,.20f,.13f),.5f);
            wood=Material("Black yew",new Color(.19f,.12f,.065f));
        }
        Material Material(string name,Color color,float metal=0,float chain=0)
        {
            var m=new Material(Resources.Load<Shader>("VigilCharacter")){name=name};
            m.SetColor("_Color",color);m.SetFloat("_Metal",metal);m.SetFloat("_Mail",chain);owned.Add(m);return m;
        }
        Mesh Lathe(string name,float[] heights,float[] radii,int sides)
        {
            int rings=heights.Length*(sides+1);
            var v=new Vector3[rings+2];var uv=new Vector2[v.Length];var triangles=new List<int>();
            for(int y=0;y<heights.Length;y++)for(int s=0;s<=sides;s++)
            {
                int i=y*(sides+1)+s;float a=s*Mathf.PI*2/sides;
                v[i]=new Vector3(Mathf.Cos(a)*radii[y]*.5f,heights[y]-.5f,Mathf.Sin(a)*radii[y]*.5f);uv[i]=new Vector2(s/(float)sides,heights[y]);
                if(y==heights.Length-1||s==sides)continue;
                int next=i+sides+1;triangles.Add(i);triangles.Add(next);triangles.Add(i+1);triangles.Add(i+1);triangles.Add(next);triangles.Add(next+1);
            }
            v[rings]=new Vector3(0,-.5f,0);v[rings+1]=new Vector3(0,.5f,0);
            for(int s=0;s<sides;s++){triangles.Add(rings);triangles.Add(s);triangles.Add(s+1);int end=(heights.Length-1)*(sides+1);triangles.Add(rings+1);triangles.Add(end+s+1);triangles.Add(end+s);}
            return Mesh(name,v,uv,triangles.ToArray());
        }
        Mesh Blade()
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
            float[] y={0,.08f,.82f,1};float[] w={.018f,.024f,.016f,0};
            for(int r=0;r<4;r++)for(int side=0;side<4;side++)
            {float a=side*Mathf.PI*.5f;v.Add(new Vector3(Mathf.Cos(a)*w[r],y[r],Mathf.Sin(a)*.013f*(r==3?0:1)));uv.Add(new Vector2(side/3f,y[r]));}
            for(int r=0;r<3;r++)for(int s=0;s<4;s++)
            {int a=r*4+s,b=r*4+(s+1)%4;tris.Add(a);tris.Add(b);tris.Add(a+4);tris.Add(b);tris.Add(b+4);tris.Add(a+4);}
            return Mesh("Diamond section longsword",v.ToArray(),uv.ToArray(),tris.ToArray());
        }
        Mesh Panel(){return Mesh("Tattered cloth panel",new[]{new Vector3(-.5f,0,0),new Vector3(.5f,0,0),new Vector3(.4f,-1,.1f),new Vector3(0,-.87f,.08f),new Vector3(-.4f,-.97f,.1f)},new[]{Vector2.zero,Vector2.right,Vector2.one,new Vector2(.5f,1),Vector2.up},new[]{0,1,3,1,2,3,0,3,4});}
        Mesh Mesh(string name,Vector3[] v,Vector2[] uv,int[] triangles)
        {var m=new Mesh{name=name};m.vertices=v;m.uv=uv;m.triangles=triangles;m.RecalculateNormals();m.RecalculateBounds();owned.Add(m);return m;}
        public static Transform Joint(Transform parent,string name,Vector3 position)
        {var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=position;return t;}
        public MeshRenderer Part(Transform parent,string name,Mesh mesh,Material material,Vector3 position,Vector3 size)
        {
            var t=Joint(parent,name,position);t.localScale=size;t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.sortingOrder=180;return r;
        }
        public void Dispose(){foreach(var o in owned)UnityEngine.Object.Destroy(o);}
    }
}
