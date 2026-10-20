using UnityEngine;
using AshenVigil.Core;

namespace AshenVigil.Unity
{
    public sealed class ExileView : System.IDisposable
    {
        readonly Transform root,wizard,hand;
        readonly SpriteRenderer portal,returnPortal,victoryPortal,thresholdPortal,light;
        readonly Material rift,robe;
        public ExileView(Transform parent,CharacterGeometry geo,ArtLibrary art)
        {
            root=CharacterGeometry.Joint(parent,"Beyond the veil",Vector3.zero);
            rift=new Material(Resources.Load<Shader>("VigilRift"));
            portal=art.Create(root,"Banishment rift","solid",260);portal.sharedMaterial=rift;
            returnPortal=art.Create(root,"Return rift","solid",110);returnPortal.sharedMaterial=rift;
            victoryPortal=art.Create(root,"Victorious passage","solid",110);victoryPortal.sharedMaterial=rift;
            thresholdPortal=art.Create(root,"Refuge passage","solid",110);thresholdPortal.sharedMaterial=rift;
            wizard=CharacterGeometry.Joint(root,"Maerun, keeper of embers",new Vector3(214.30f,-14.60f,-.75f));
            robe=new Material(geo.cape);robe.SetColor("_Color",new Color(.045f,.14f,.24f));
            geo.Part(wizard,"Indigo robe",geo.plate,robe,new Vector3(0,.38f,0),new Vector3(.50f,.78f,.34f));
            geo.Part(wizard,"Hood",geo.helmet,robe,new Vector3(0,.91f,0),new Vector3(.32f,.35f,.30f));
            geo.Part(wizard,"Face in shadow",geo.round,geo.dark,new Vector3(0,.91f,-.15f),new Vector3(.20f,.23f,.08f));
            geo.Part(wizard,"Silver beard",geo.helmet,geo.bone,new Vector3(0,.77f,-.19f),new Vector3(.12f,.25f,.08f));
            hand=CharacterGeometry.Joint(wizard,"Staff hand",new Vector3(.30f,.60f,0));
            geo.Part(hand,"Gnarled staff",geo.plate,geo.wood,new Vector3(.03f,.06f,0),new Vector3(.035f,1.35f,.035f));
            geo.Part(hand,"Covenant crystal",geo.helmet,geo.edge,new Vector3(.03f,.79f,0),new Vector3(.13f,.22f,.12f));
            geo.Part(wizard,"Sleeve",geo.plate,robe,new Vector3(.18f,.65f,0),new Vector3(.32f,.20f,.23f));
            light=art.Create(root,"Wizard staff light","fog",220);
        }
        public void Update(GameSimulation g)
        {
            bool capture=g.Story.Stage==ExileStage.Banishment;float t=g.Story.Clock;
            portal.enabled=capture&&t>2;float grow=Mathf.Clamp01((t-2)/1.2f);
            ArtLibrary.Place(portal,g.Story.CapturedX+195,ExileStory.Floor-190,230*grow,390*grow);portal.transform.position+=Vector3.back*1.2f;
            returnPortal.enabled=Mathf.Abs(g.Player.x-20990)<1800;
            ArtLibrary.Place(returnPortal,20990,ExileStory.Floor-95,105,190);
            victoryPortal.enabled=g.Boss.Defeated&&g.Player.x<20740;
            ArtLibrary.Place(victoryPortal,19920,ExileStory.Floor-95,105,190);
            thresholdPortal.enabled=g.State.flags.Contains(ExileStory.Exiled)&&g.Player.x<20740;
            ArtLibrary.Place(thresholdPortal,17900,ExileStory.Floor-95,105,190);
            wizard.gameObject.SetActive(g.Player.x>20400);hand.localRotation=Quaternion.Euler(0,0,Mathf.Sin(g.Time)*2);
            light.enabled=wizard.gameObject.activeSelf;
            ArtLibrary.Place(light,21463,1322,75,85);light.color=new Color(.1f,.55f,1,.8f);
            light.transform.position+=Vector3.back;
        }
        public void Dispose(){Object.Destroy(root.gameObject);Object.Destroy(rift);Object.Destroy(robe);}
    }
}
