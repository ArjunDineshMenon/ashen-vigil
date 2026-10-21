using UnityEngine;
using AshenVigil.Core;
namespace AshenVigil.Unity
{
    public sealed class FurnaceView : System.IDisposable
    {
        readonly Transform root;readonly Material lava,rift;
        readonly SpriteRenderer[] embers=new SpriteRenderer[64],heat=new SpriteRenderer[4];
        readonly SpriteRenderer exit;
        public FurnaceView(Transform parent,ArtLibrary art)
        {
            root=CharacterGeometry.Joint(parent,"The Furnace Cloister",Vector3.zero);
            lava=new Material(Resources.Load<Shader>("VigilLava"));rift=new Material(Resources.Load<Shader>("VigilRift"));
            for(int i=0;i<FurnaceWorld.Lava.Length;i++)
            {
                var p=FurnaceWorld.Lava[i];var lake=art.Create(root,"Molten crossing "+i,"solid",10);lake.sharedMaterial=lava;
                ArtLibrary.Place(lake,p.x+p.w/2,p.y+p.h/2,p.w,p.h);
                heat[i]=art.Create(root,"Furnace updraft","fog",210);
            }
            for(int i=0;i<embers.Length;i++)embers[i]=art.Create(root,"Floating ash","solid",220);
            exit=art.Create(root,"Furnace return rift","solid",110);exit.sharedMaterial=rift;ArtLibrary.Place(exit,28150,1365,100,190);
        }
        public void Update(GameSimulation g,bool low)
        {
            bool visible=g.Player.x>21700;root.gameObject.SetActive(visible);if(!visible)return;
            exit.enabled=g.State.flags.Contains(FurnaceWorld.Complete);
            for(int i=0;i<heat.Length;i++)
            {var p=FurnaceWorld.Lava[i];ArtLibrary.Place(heat[i],p.x+p.w/2,p.y-75,400,190);heat[i].color=new Color(1,.16f,.025f,.32f+Mathf.Sin(g.Time*2+i)*.04f);}
            for(int i=0;i<embers.Length;i++)
            {
                var r=embers[i];r.enabled=!low||i<24;if(!r.enabled)continue;
                float age=Mathf.Repeat(g.Time*.15f+i*.071f,1),x=g.Player.Center+Mathf.Repeat(i*97.7f-g.Player.Center,1250)-625;
                ArtLibrary.Place(r,x+Mathf.Sin(age*6+i)*35,1550-age*600,1.4f+(i%3),2.5f+(i%3));r.color=new Color(1,.25f,.035f,Mathf.Sin(age*Mathf.PI)*.8f);
            }
        }
        public void Dispose(){Object.Destroy(root.gameObject);Object.Destroy(lava);Object.Destroy(rift);}
    }
}
