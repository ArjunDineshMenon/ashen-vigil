using System;
using System.Collections.Generic;
using UnityEngine;
using AshenVigil.Core;

namespace AshenVigil.Unity
{
    public sealed class AshenVigilGame : MonoBehaviour
    {
        const string SaveKey="ashen-vigil-unity-v1";
        GameSimulation game;
        ArtLibrary art;
        WorldView world;
        KnightView traveler;
        GatekeeperView keeper;
        ExileView exile;
        FurnaceView furnace;
        CharacterGeometry characters;
        readonly List<ActorView> enemies=new List<ActorView>();
        readonly List<SpriteRenderer> arrows=new List<SpriteRenderer>();
        Camera view;
        AudioSource audioSource;
        AudioClip rustle;
        AudioClip bossImpact,bossRoar;
        float impactSoundAfter;
        Texture2D parchment,leather;
        GUIStyle titleStyle,bodyStyle,buttonStyle,hudStyle,deathStyle;
        Font deathFont;
        string menu="title",message="",readTitle="",readText="",failure;
        float messageUntil,cameraX,cameraY,displayWill,willPulse;
        string inscriptionTitle="",inscriptionText="";
        float inscriptionUntil;
        int selection;
        bool low,sound;
        bool reviewing;
        PlayerReview review;
        BossPlayerReview bossReview;
        StoryPlayerReview storyReview;
        FurnacePlayerReview furnaceReview;
        bool practice,practiceFurnace;
        string pilgrimageSnapshot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if(FindFirstObjectByType<AshenVigilGame>()==null)new GameObject("Ashen Vigil").AddComponent<AshenVigilGame>();
        }
        void Awake()
        {
            try
            {
                Application.targetFrameRate=60;QualitySettings.vSyncCount=1;
                bool reviewBoss=Array.IndexOf(Environment.GetCommandLineArgs(),"-vigil-boss-review")>=0;
                bool reviewStory=Array.IndexOf(Environment.GetCommandLineArgs(),"-vigil-story-review")>=0;
                bool reviewFurnace=Array.IndexOf(Environment.GetCommandLineArgs(),"-vigil-furnace-review")>=0;
                reviewing=reviewFurnace||reviewStory||reviewBoss||Array.IndexOf(Environment.GetCommandLineArgs(),"-vigil-review")>=0;
                low=PlayerPrefs.GetInt("ashen-vigil-unity-low",0)==1;
                sound=PlayerPrefs.GetInt("ashen-vigil-unity-sound",1)==1;
                art=new ArtLibrary();characters=new CharacterGeometry();parchment=Resources.Load<Texture2D>("Art/parchment");leather=Resources.Load<Texture2D>("Art/leather");
                var cameraObject=new GameObject("Graveyard Camera");cameraObject.transform.SetParent(transform);
                view=cameraObject.AddComponent<Camera>();view.orthographic=true;view.orthographicSize=2.8f;view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=new Color(.025f,.04f,.055f);
                view.nearClipPlane=.01f;view.farClipPlane=50;cameraObject.AddComponent<AudioListener>();
                audioSource=gameObject.AddComponent<AudioSource>();audioSource.playOnAwake=false;
                var samples=new float[6615];var random=new System.Random(41);
                for(int i=0;i<samples.Length;i++)samples[i]=(float)(random.NextDouble()*2-1)*Mathf.Pow(1-i/(float)samples.Length,3)*.15f;
                rustle=AudioClip.Create("Cloth and steel",samples.Length,1,44100,false);rustle.SetData(samples,0);
                bossImpact=HeavySound("Stone and infernal impact",.65f,75);bossRoar=HeavySound("Gatekeeper resonance",1.7f,46);
                SaveData save=null;
                try{if(!reviewing&&PlayerPrefs.HasKey(SaveKey))save=JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey));}catch(Exception e){Debug.LogWarning("Save could not be read: "+e.Message);}
                StartWorld(save);
                if(reviewing){if(reviewFurnace)furnaceReview=new FurnacePlayerReview(game);else if(reviewStory)storyReview=new StoryPlayerReview(game);else if(reviewBoss)bossReview=new BossPlayerReview(game);else review=new PlayerReview(game);menu="";}
            }
            catch(Exception e){failure="The graveyard could not be opened.\n"+e.Message;Debug.LogException(e);}
        }
        void StartWorld(SaveData state)
        {
            if(world!=null)world.Dispose();if(traveler!=null)traveler.Dispose();if(keeper!=null)keeper.Dispose();
            if(exile!=null)exile.Dispose();
            if(furnace!=null)furnace.Dispose();
            foreach(var e in enemies)e.Dispose();enemies.Clear();
            foreach(var a in arrows)Destroy(a.gameObject);arrows.Clear();
            var data=Resources.Load<TextAsset>("World/graveyard");if(data==null)throw new InvalidOperationException("World/graveyard.json is missing.");
            game=new GameSimulation(JsonUtility.FromJson<WorldData>(data.text),state);
            world=new WorldView(transform,art,game);traveler=new KnightView(transform,characters,art,"Knight");
            keeper=new GatekeeperView(transform,characters,art);
            exile=new ExileView(transform,characters,art);
            furnace=new FurnaceView(transform,art);
            foreach(var z in game.Combat.Enemies)enemies.Add(new ActorView(transform,art,z.id,160));
            for(int i=0;i<24;i++)arrows.Add(art.Create(transform,"Arrow "+i,"arrow",190));
            cameraX=game.Player.Center+110;cameraY=game.Player.y-80;
            displayWill=game.State.will;
        }
        void Update()
        {
            if(game==null||failure!=null)return;
            if(Input.GetKeyDown(KeyCode.O)){sound=!sound;PlayerPrefs.SetInt("ashen-vigil-unity-sound",sound?1:0);}
            bool closeInscription=inscriptionUntil>Time.unscaledTime&&(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.E));
            if(closeInscription)inscriptionUntil=0;
            else if(!game.Dead&&Input.GetKeyDown(KeyCode.Escape))SetMenu(menu==""?"pause":menu=="title"?"title":"");
            if(menu==""&&!game.Dead&&!game.Story.Active)
            {
                if(Input.GetKeyDown(KeyCode.I))SetMenu("inventory");
                else if(Input.GetKeyDown(KeyCode.M))SetMenu("map");
                else if(Input.GetKeyDown(KeyCode.G))SetMenu("graphics");
            }
            if(menu=="")
            {
                var input=new Controls{left=Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow),right=Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow),
                    up=Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow),down=Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow),
                    sprint=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift),jump=Input.GetKeyDown(KeyCode.Space),jumpRelease=Input.GetKeyUp(KeyCode.Space),
                    dash=Input.GetKeyDown(KeyCode.K)||Input.GetKeyDown(KeyCode.L),attack=Input.GetKeyDown(KeyCode.J),special=Input.GetKeyDown(KeyCode.V),skip=Input.GetKeyDown(KeyCode.Return),interact=!closeInscription&&Input.GetKeyDown(KeyCode.E),heal=Input.GetKeyDown(KeyCode.Q)};
                if(review!=null)input=review.Next();
                if(bossReview!=null)input=bossReview.Next();
                if(storyReview!=null)input=storyReview.Next();
                if(furnaceReview!=null)input=furnaceReview.Next();
                game.Update(Time.unscaledDeltaTime,input);
                foreach(var e in game.Events)
                {
                    if(e.type=="save")Save();
                    if(e.type=="read"){readTitle=e.title;readText=e.text;if(storyReview==null&&furnaceReview==null)SetMenu("read");}
                    if(e.type=="inscription"){inscriptionTitle=e.title;inscriptionText=e.text;inscriptionUntil=Time.unscaledTime+16;}
                    if(e.type=="message"||e.type=="region"){message=e.text;messageUntil=Time.unscaledTime+3.5f;}
                    if(e.type=="respawn"){cameraX=game.Player.Center+110;cameraY=game.Player.y-80;}
                    if(e.type=="death"){menu="";messageUntil=inscriptionUntil=0;}
                    if(e.type=="boss-start"){messageUntil=inscriptionUntil=0;}
                    if(e.type=="boss-transform"){messageUntil=inscriptionUntil=0;}
                    if(e.type=="exile-start"||e.type=="exile-arrival"){messageUntil=inscriptionUntil=0;menu="";if(sound)audioSource.PlayOneShot(bossRoar,.5f);}
                    if(sound&&(e.type=="boss-transform"||e.type=="boss-enraged"||e.type=="boss-victory"))
                    {audioSource.pitch=1;audioSource.PlayOneShot(bossRoar,.65f);}
                    if(sound&&(e.type=="boss-land"||e.type=="boss-impact"||e.type=="boss-release")&&Time.unscaledTime>impactSoundAfter)
                    {impactSoundAfter=Time.unscaledTime+.12f;audioSource.pitch=.9f;audioSource.PlayOneShot(bossImpact,e.type=="boss-release"?.35f:.65f);}
                    if(e.type=="will")willPulse=.65f;
                    if(e.type=="will-prime"||e.type=="will-empty")willPulse=.45f;
                    // Combat communicates through movement, sound and impact, without subtitles.
                    if(sound&&(e.type=="sword-swing"||e.type=="enemy-hit"||e.type=="perfect-dodge"||e.type=="arrow-shot"||e.type=="land"||e.type=="hurt"))
                    {audioSource.pitch=e.type=="hurt"?.6f:e.type=="perfect-dodge"?1.6f:1;audioSource.PlayOneShot(rustle,.5f);}
                }
                game.Events.Clear();
            }
            else
            {
                if(Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.Tab))selection++;
                if(Input.GetKeyDown(KeyCode.UpArrow))selection--;
            }
            displayWill=Mathf.Lerp(displayWill,game.State.will,1-Mathf.Exp(-Time.unscaledDeltaTime*7));willPulse=Mathf.Max(0,willPulse-Time.unscaledDeltaTime);
            float zoom=game.Player.grounded&&Math.Abs(game.Player.vx)<230?2.8f:3.25f;
            if(game.Boss.Active)zoom=game.Boss.Transforming?3.6f:game.Boss.Enraged?4.6f:4.3f;
            if(game.Story.Stage==ExileStage.Banishment)zoom=3.6f;
            if(game.Player.x>=22400)zoom=3.15f;
            view.orthographicSize=Mathf.Lerp(view.orthographicSize,zoom,1-Mathf.Exp(-Time.unscaledDeltaTime*3));
            float width=view.orthographicSize*200*view.aspect;
            float targetX=Mathf.Clamp(game.Player.Center+110+game.Player.vx*.25f,width/2,game.World.width-width/2);
            float targetY=Mathf.Clamp(game.Player.y-80,260,game.World.height-360);
            if(game.Player.x>=22400)targetY=Mathf.Min(1380,game.Player.y+250);
            if(game.Boss.Active)
            {
                targetX=Mathf.Clamp(game.Player.Center+Mathf.Clamp((game.Boss.Body.Center-game.Player.Center)*.5f,-220,220),BossEncounter.Left+width*.5f,BossEncounter.Right-width*.5f);
                targetY=BossEncounter.Floor-250;
                if(game.Boss.Transforming){targetX=game.Boss.Body.Center;targetY=BossEncounter.Floor-260;}
            }
            if(game.Story.Stage==ExileStage.Banishment){targetX=game.Story.CapturedX+80;targetY=ExileStory.Floor-210;}
            cameraX=Mathf.Lerp(cameraX,targetX,1-Mathf.Exp(-Time.deltaTime*5));cameraY=Mathf.Lerp(cameraY,targetY,1-Mathf.Exp(-Time.deltaTime*4));
            float impact=game.Boss.Impact*.065f;
            view.transform.position=new Vector3(cameraX*.01f+Mathf.Sin(game.Time*67)*impact,-cameraY*.01f+Mathf.Cos(game.Time*79)*impact,-10);
            world.Update(cameraX,cameraY,width,game.Time,low);traveler.Traveler(game);keeper.Update(game);exile.Update(game);furnace.Update(game,low);
            for(int i=0;i<enemies.Count;i++)enemies[i].Zombie(game.Combat.Enemies[i],game);
            for(int i=0;i<arrows.Count;i++)
            {
                var r=arrows[i];r.enabled=i<game.Combat.Arrows.Count;if(!r.enabled)continue;
                var a=game.Combat.Arrows[i];ArtLibrary.Place(r,a.x,a.y,29,4,Mathf.Atan2(a.vy,a.vx));
            }
        }
        void SetMenu(string value){menu=value;selection=0;if(game!=null){game.ClearInput();if(value!="")game.EndFocus();}}
        void Save()
        {
            if(game==null||reviewing||practice)return;
            try{PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(game.State));PlayerPrefs.Save();}
            catch(Exception e){message="Progress could not be saved on this device.";messageUntil=Time.unscaledTime+5;Debug.LogWarning(e.Message);}
        }
        void OnApplicationPause(bool paused){if(paused)Save();}
        void OnApplicationQuit(){Save();}
        void OnDestroy()
        {
            if(world!=null)world.Dispose();if(traveler!=null)traveler.Dispose();if(keeper!=null)keeper.Dispose();foreach(var e in enemies)e.Dispose();
            if(exile!=null)exile.Dispose();
            if(furnace!=null)furnace.Dispose();
            if(characters!=null)characters.Dispose();if(art!=null)art.Dispose();if(rustle!=null)Destroy(rustle);
            if(bossImpact!=null)Destroy(bossImpact);if(bossRoar!=null)Destroy(bossRoar);
            if(deathFont!=null)Destroy(deathFont);
        }
        void Styles()
        {
            if(titleStyle!=null)return;
            var ink=new Color(.16f,.11f,.065f);
            titleStyle=new GUIStyle(GUI.skin.label){fontSize=34,alignment=TextAnchor.MiddleCenter,wordWrap=true};titleStyle.normal.textColor=ink;
            bodyStyle=new GUIStyle(GUI.skin.label){fontSize=19,wordWrap=true};bodyStyle.normal.textColor=ink;
            buttonStyle=new GUIStyle(GUI.skin.button){fontSize=20,alignment=TextAnchor.MiddleLeft,padding=new RectOffset(20,20,8,8)};
            hudStyle=new GUIStyle(GUI.skin.label){fontSize=18,wordWrap=true};hudStyle.normal.textColor=new Color(.87f,.83f,.7f);
            deathFont=Font.CreateDynamicFontFromOSFont("Georgia",64);
            deathStyle=new GUIStyle(GUI.skin.label){font=deathFont,fontSize=64,alignment=TextAnchor.MiddleCenter};
        }
        static AudioClip HeavySound(string name,float duration,float frequency)
        {
            const int rate=44100;var samples=new float[(int)(duration*rate)];var rng=new System.Random(199);float noise=0,phase=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate,u=t/duration;phase+=(frequency*(1.5f-u))*Mathf.PI*2/rate;
                noise=Mathf.Lerp(noise,(float)rng.NextDouble()*2-1,.10f);
                float envelope=Mathf.Min(1,t/.008f)*Mathf.Pow(1-u,2.4f);
                samples[i]=(Mathf.Sin(phase)*.42f+Mathf.Sin(phase*.51f)*.24f+noise*.45f)*envelope;
            }
            var clip=AudioClip.Create(name,samples.Length,1,rate,false);clip.SetData(samples,0);return clip;
        }
        void OnGUI()
        {
            Styles();float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,(Screen.height-720*scale)/2,0),Quaternion.identity,new Vector3(scale,scale,1));
            if(failure!=null){GUI.Box(new Rect(180,180,920,320),"");GUI.Label(new Rect(220,220,840,250),failure,hudStyle);return;}
            if(game==null)return;
            if(game.Dead)
            {
                float t=game.DeathTime;var matrix=GUI.matrix;GUI.matrix=Matrix4x4.identity;
                float darkness=t>=GameSimulation.DeathReveal?1:Mathf.Lerp(.18f,.84f,Mathf.Clamp01(t/.65f));
                GUI.color=new Color(0,0,0,darkness);GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);GUI.matrix=matrix;GUI.color=Color.white;
                if(t<GameSimulation.DeathReveal)
                {
                    float opacity=Mathf.Clamp01((t-.15f)/.45f)*Mathf.Clamp01((GameSimulation.DeathReveal-t)/.25f);
                    deathStyle.normal.textColor=new Color(.61f,.09f,.065f,opacity);
                    GUI.Label(new Rect(140,285,1000,150),"Y O U   D I E D",deathStyle);
                }
                return;
            }
            if(menu=="")
            {
                GUI.color=new Color(.30f,.24f,.14f,.96f);GUI.DrawTexture(new Rect(29,29,414,18),Texture2D.whiteTexture);
                GUI.color=new Color(.055f,.025f,.02f,.95f);GUI.DrawTexture(new Rect(32,32,408,12),Texture2D.whiteTexture);
                GUI.color=new Color(.60f,.055f,.045f);GUI.DrawTexture(new Rect(33,33,406*game.State.health/100f,10),Texture2D.whiteTexture);
                GUI.color=new Color(.89f,.20f,.12f,.50f);GUI.DrawTexture(new Rect(33,33,406*game.State.health/100f,2),Texture2D.whiteTexture);GUI.color=Color.white;
                GUI.color=new Color(.24f,.25f,.30f,.96f);GUI.DrawTexture(new Rect(29,52,414,13),Texture2D.whiteTexture);
                GUI.color=new Color(.015f,.03f,.065f,.95f);GUI.DrawTexture(new Rect(32,55,408,7),Texture2D.whiteTexture);
                GUI.color=new Color(.12f+willPulse*.18f,.36f+willPulse*.3f,.85f);GUI.DrawTexture(new Rect(33,55,406*displayWill/100f,7),Texture2D.whiteTexture);GUI.color=Color.white;
                if(practice)GUI.Label(new Rect(1010,30,250,35),"Practice · no save",hudStyle);
                if(game.Boss.Active)
                {
                    GUI.Label(new Rect(275,576,730,30),game.Boss.Enraged?"THE OSSUARY GATEKEEPER · UNBOUND":"THE OSSUARY GATEKEEPER",hudStyle);
                    GUI.color=new Color(.40f,.30f,.18f);GUI.DrawTexture(new Rect(275,611,730,17),Texture2D.whiteTexture);
                    GUI.color=new Color(.075f,.035f,.045f);GUI.DrawTexture(new Rect(278,614,724,11),Texture2D.whiteTexture);
                    GUI.color=new Color(.60f,.06f,.09f);GUI.DrawTexture(new Rect(278,614,724*game.Boss.Health/BossEncounter.MaxHealth,11),Texture2D.whiteTexture);GUI.color=Color.white;
                }
                if(game.Boss.Defeated&&game.Boss.DefeatTime<5)
                {
                    deathStyle.normal.textColor=new Color(.82f,.68f,.35f,Mathf.Clamp01(game.Boss.DefeatTime)*Mathf.Clamp01(5-game.Boss.DefeatTime));
                    GUI.Label(new Rect(90,260,1100,130),"E N E M Y   F E L L E D",deathStyle);
                    GUI.Label(new Rect(410,385,650,40),"Will restored · two healing draughts recovered",hudStyle);
                }
                GUI.Label(new Rect(30,665,1180,45),"A/D move   Shift run   Space jump   J combo   W+J sky   S+J low   V empower (50 Will)   K/L roll   E interact   Q heal",hudStyle);
                if(game.Near!=null)GUI.Label(new Rect(450,612,600,35),"E · "+Prompt(game.Near),hudStyle);
                if(Time.unscaledTime<messageUntil)
                {GUI.DrawTexture(new Rect(360,105,560,76),parchment,ScaleMode.StretchToFill);GUI.Label(new Rect(382,120,516,50),message,bodyStyle);}
                if(Time.unscaledTime<inscriptionUntil)
                {
                    GUI.DrawTexture(new Rect(745,155,495,205),parchment,ScaleMode.StretchToFill);
                    GUI.Label(new Rect(770,172,445,32),inscriptionTitle,bodyStyle);
                    GUI.Label(new Rect(770,210,445,115),inscriptionText,bodyStyle);
                    GUI.Label(new Rect(770,326,445,25),"E / Esc · fold the scroll",bodyStyle);
                }
                if(game.Boss.Transforming||game.Story.Active)
                {
                    GUI.color=Color.black;GUI.DrawTexture(new Rect(0,0,1280,72),Texture2D.whiteTexture);GUI.DrawTexture(new Rect(0,648,1280,72),Texture2D.whiteTexture);GUI.color=Color.white;
                    GUI.Label(new Rect(1060,675,200,32),"Enter · skip",hudStyle);
                    if(game.Story.Active)
                    {
                        float black=game.Story.Stage==ExileStage.Banishment?Mathf.Clamp01((game.Story.Clock-5.3f)/.6f):1-Mathf.Clamp01(game.Story.Clock/.9f);
                        GUI.color=new Color(0,0,0,black);GUI.DrawTexture(new Rect(0,0,1280,720),Texture2D.whiteTexture);GUI.color=Color.white;
                    }
                }
                return;
            }
            GUI.color=new Color(0,0,0,.6f);GUI.DrawTexture(new Rect(0,0,1280,720),Texture2D.whiteTexture);GUI.color=Color.white;
            bool cover=menu=="title";
            GUI.DrawTexture(new Rect(210,65,860,595),cover?leather:parchment,ScaleMode.StretchToFill);
            titleStyle.normal.textColor=cover?new Color(.86f,.73f,.47f):new Color(.16f,.11f,.065f);
            GUI.Label(new Rect(260,90,760,85),cover?"A S H E N   V I G I L":MenuTitle(),titleStyle);
            var labels=new List<string>();var actions=new List<Action>();
            Action<string,Action> add=(label,action)=>{labels.Add(label);actions.Add(action);};
            float top=205;
            if(cover)
            {
                GUI.Label(new Rect(410,170,550,50),"THE FORSAKEN GRAVEYARD",hudStyle);
                add(practice?"Return to your pilgrimage":"Continue your pilgrimage",()=>{if(practice)EndPractice();else SetMenu("");});
                add("Practice encounters",()=>SetMenu("practice"));
                add("Through the mist · graphics",()=>SetMenu("graphics"));
            }
            else if(menu=="practice")
            {
                GUI.Label(new Rect(290,175,700,65),"The Gatekeeper awaits at the end of the graveyard road in your pilgrimage. These shortcuts are optional and do not save progress.",bodyStyle);top=270;
                add("Challenge the Gatekeeper · practice, no save",()=>StartPractice());
                add("Explore the Furnace · practice, no save",()=>StartPractice(true));
                add("Return to the cover",()=>SetMenu("title"));
            }
            else if(menu=="pause")
            {
                add("Continue your vigil",()=>SetMenu(""));add("Relics · inventory",()=>SetMenu("inventory"));
                add("The old road · map",()=>SetMenu("map"));add("Through the mist · graphics",()=>SetMenu("graphics"));
                if(practice){add("Restart practice",()=>StartPractice(practiceFurnace));add("Return to your pilgrimage",()=>EndPractice());}
                else{add("Begin a new pilgrimage",()=>SetMenu("reset"));add("Return to the cover",()=>SetMenu("title"));}
            }
            else if(menu=="read")
            {
                GUI.Label(new Rect(290,190,700,330),readText,bodyStyle);top=535;add("Fold the scroll",()=>SetMenu(""));
            }
            else if(menu=="inventory")
            {
                foreach(var item in game.World.items)if(game.State.inventory.Contains(item.id))
                {
                    var captured=item;
                    if(string.IsNullOrEmpty(item.slot))add(item.name+" · carried",()=>{});
                    else add(item.name+((game.State.equipped.sword==item.id||game.State.equipped.armor==item.id)?" · equipped":" · equip"),()=>game.Equip(captured.id));
                }
                if(labels.Count==0)GUI.Label(new Rect(290,175,700,40),"No relics yet. Follow the road to the fallen watchman.",bodyStyle);
                add("Return",()=>SetMenu(""));
            }
            else if(menu=="map")
            {
                for(int i=0;i<game.World.regions.Length;i++)
                {var r=game.World.regions[i];GUI.Label(new Rect(300,185+i*34,700,32),r.numeral+"   "+r.name+(game.State.visited.Contains(r.id)?"  · discovered":""),bodyStyle);}
                top=550;add("Return",()=>SetMenu(""));
            }
            else if(menu=="graphics")
            {
                GUI.Label(new Rect(300,180,700,60),"Choose the density of mist and drifting embers.",bodyStyle);top=260;
                add("Standard"+(!low?" · selected":""),()=>SetQuality(false));add("Low"+(low?" · selected":""),()=>SetQuality(true));add("Return",()=>SetMenu("pause"));
            }
            else if(menu=="reset")
            {
                GUI.Label(new Rect(300,190,700,100),"Begin again? This replaces your Unity save, including relics and resting flame.",bodyStyle);top=330;
                add("Keep this vigil",()=>SetMenu("pause"));add("Begin anew",()=>{StartWorld(null);Save();SetMenu("");});
            }
            selection=labels.Count==0?0:(selection%labels.Count+labels.Count)%labels.Count;
            float row=menu=="inventory"&&labels.Count>7?44:52;
            for(int i=0;i<labels.Count;i++)
            {
                GUI.backgroundColor=selection==i?new Color(.7f,.56f,.34f):new Color(.34f,.29f,.21f);
                if(GUI.Button(new Rect(300,top+i*row,680,row-8),(selection==i?"›  ":"   ")+labels[i],buttonStyle))actions[i]();
            }
            GUI.backgroundColor=Color.white;
            if(Event.current.type==EventType.KeyDown&&(Event.current.keyCode==KeyCode.Return||Event.current.keyCode==KeyCode.KeypadEnter)&&actions.Count>0)
            {actions[selection]();Event.current.Use();}
            GUI.Label(new Rect(300,605,700,32),"↑ / ↓ choose   Enter confirm   Esc return   O sound "+(sound?"on":"off"),cover?hudStyle:bodyStyle);
        }
        string MenuTitle(){return menu=="practice"?"Practice encounters":menu=="read"?readTitle:menu=="inventory"?"Relics of the forgotten":menu=="map"?"The old road":menu=="graphics"?"Through the mist":menu=="reset"?"A new pilgrimage":"The traveler’s journal";}
        void StartPractice(bool furnacePractice=false)
        {
            if(!practice){Save();pilgrimageSnapshot=JsonUtility.ToJson(game.State);}
            practice= true;practiceFurnace=furnacePractice;var state=new SaveData{checkpoint=furnacePractice?ExileStory.Refuge:"keeper-flame",heals=6,will=100};
            state.flags.Add(BossEncounter.RoadFlag);state.inventory.Add("rusted-sword");state.equipped.sword="rusted-sword";
            if(furnacePractice){state.flags.Add(ExileStory.Exiled);state.flags.Add(ExileStory.Gift);state.inventory.Add("rift-sword");state.inventory.Add("cinder-armor");state.equipped.sword="rift-sword";state.equipped.armor="cinder-armor";}
            StartWorld(state);SetMenu("");message="Practice encounter · your pilgrimage save is untouched";messageUntil=Time.unscaledTime+4;
        }
        void EndPractice()
        {var state=JsonUtility.FromJson<SaveData>(pilgrimageSnapshot);practice=false;StartWorld(state);SetMenu("");}
        static string Prompt(WorldObject o){return o.type=="furnace-bell"?"Ring the furnace bell":o.type=="furnace-return"?"Return to Maerun":o.type=="wizard"?"Speak to Maerun":o.type=="return-rift"?"Return to the graveyard":o.type=="exile-rift"?"Enter the rift":o.type=="flame"?"Rest at the flame":o.type=="chest"?"Open chest":o.type=="key"?"Take the dungeon key":o.type=="inscription"?"Read inscription":o.type=="lever"?"Pull the lever":o.type=="bell"?"Ring the bell":o.type=="door"?"Open the ossuary":"Touch the seal";}
        void SetQuality(bool value){low=value;PlayerPrefs.SetInt("ashen-vigil-unity-low",low?1:0);QualitySettings.antiAliasing=low?0:2;}
    }
}
