using System.Collections.Generic;
using UnityEngine;
using AshenVigil.Core;

namespace AshenVigil.Unity
{
    public sealed class ActorView
    {
        readonly Transform root;
        readonly ArtLibrary art;
        readonly int order;
        readonly Dictionary<string,SpriteRenderer> parts=new Dictionary<string,SpriteRenderer>();
        readonly float[] footX=new float[2];
        readonly bool[] footPlanted=new bool[2];
        float smoothedLean,smoothedBob,lastTime=-1;
        public ActorView(Transform parent,ArtLibrary art,string name,int order)
        {this.art=art;this.order=order;root=new GameObject(name).transform;root.SetParent(parent);}
        void Clear(){foreach(var r in parts.Values)r.enabled=false;}
        SpriteRenderer Piece(string key,string sprite,float x,float y,float w,float h,float rotation=0,int face=1,float alpha=1,int layer=0)
        {
            SpriteRenderer r;if(!parts.TryGetValue(key,out r)){r=art.Create(root,key,sprite,order+layer);parts.Add(key,r);}
            r.enabled=true;r.sprite=art.Get(sprite);r.color=new Color(1,1,1,alpha);ArtLibrary.Place(r,x,y,w,h,rotation,face);return r;
        }
        void Local(Body p,BodyPose pose,string key,string sprite,Point pos,float w,float h,float angle=0,int layer=0,float alpha=1)
        {Point q=pose.World(p,pos);float scale=p.h/(pose.referenceHeight>0?pose.referenceHeight:54);Piece(key,sprite,q.x,q.y,w*scale,h*scale,(pose.roll+angle)*pose.facing,pose.facing,alpha,layer);}
        void Segment(string key,string sprite,Point a,Point b,float width,int half=-1,int facing=1,int layer=0)
        {
            float angle=Mathf.Atan2(b.y-a.y,b.x-a.x)-Mathf.PI/2;
            var r=Piece(key,sprite,(a.x+b.x)/2,(a.y+b.y)/2,width,Mathf.Max(.1f,Maths.Distance(b.x-a.x,b.y-a.y)),angle,facing,1,layer);
            if(half>=0){r.sprite=art.Slice(sprite,half,2);ArtLibrary.Place(r,(a.x+b.x)/2,(a.y+b.y)/2,width,Mathf.Max(.1f,Maths.Distance(b.x-a.x,b.y-a.y)),angle,facing);}
        }
        static Point Joint(Point a,Point b,float upper,float lower,int bend)
        {
            float dx=b.x-a.x,dy=b.y-a.y,d=Mathf.Clamp(Mathf.Sqrt(dx*dx+dy*dy),.001f,upper+lower-.001f);
            float angle=Mathf.Atan2(dy,dx)+Mathf.Acos(Mathf.Clamp((upper*upper+d*d-lower*lower)/(2*upper*d),-1,1))*bend;
            return new Point(a.x+Mathf.Cos(angle)*upper,a.y+Mathf.Sin(angle)*upper);
        }
        static float Foot(GameSimulation game,float x,float feet)
        {
            float result=feet,best=16;
            foreach(var s in game.Solids)if(x>=s.x&&x<=s.x+s.w)
            {float h=s.Height(x),d=Mathf.Abs(h-feet);if(d<best){best=d;result=h;}}return result;
        }
        void Legs(Body p,BodyPose pose,GameSimulation game,bool undead)
        {
            bool rolling=p.action!=null&&p.action.kind=="dodge";
            for(int i=0;i<2;i++)
            {
                float cycle=Mathf.Repeat(p.phase+i*.5f,1),x=i==0?-6:6,y=-1;
                float scale=p.h/(pose.referenceHeight>0?pose.referenceHeight:54);
                var enemy=p as Enemy;float attackWeight=enemy!=null?AttackWeight(enemy.attack):0;
                if(enemy!=null&&enemy.attack!=null&&p.grounded)
                {
                    // Brace the rear leg and step through with the front leg as the hips drive the blow.
                    x=i==0?-14-Mathf.Max(0,attackWeight)*3:15+Mathf.Max(0,attackWeight)*9;
                    footPlanted[i]=false;
                }
                else if(p.grounded&&Mathf.Abs(p.vx)>12&&p.action==null)
                {
                    float stance=Mathf.Abs(p.vx)>150?.34f:.60f;
                    if(cycle<stance)
                    {if(!footPlanted[i]||Mathf.Abs(footX[i]-p.Center)>36)footX[i]=p.Center+17*pose.facing*scale;footPlanted[i]=true;x=(footX[i]-p.Center)/scale*pose.facing;}
                    else{footPlanted[i]=false;float t=(cycle-stance)/(1-stance);x=Mathf.Lerp(-20,17,SwordMotion.Ease(t));y=-Mathf.Sin(t*Mathf.PI)*(Mathf.Abs(p.vx)>150?16:9);}
                }
                else footPlanted[i]=false;
                if(p.grounded)y+=Foot(game,p.Center+x*pose.facing,p.Feet)-p.Feet;
                if(!p.grounded){x=i==0?-9:13;y=p.vy<0?(i==0?-16:-9):-5;}
                if(pose.rest>0){x=i==0?-13:17;y=-1;}
                if(rolling){x=i==0?-14:12;y=-12;}
                if(p.climbing){x=i==0?-8:9;y=-8-(Mathf.Sin(game.Time*8+i*Mathf.PI)+1)*9;}
                var foot=new Point(x,y);var hip=new Point(pose.hip.x+(i==0?-3:3),pose.hip.y);
                var knee=pose.rest>0?new Point(i==0?-1:16,-3):Joint(hip,foot,17,18,-1);
                string id=undead?"undead-leg":"leg";
                Segment("thigh"+i,id,pose.World(p,hip),pose.World(p,knee),9*scale,0,pose.facing,i);
                Segment("calf"+i,id,pose.World(p,knee),pose.World(p,foot),8*scale,1,pose.facing,i);
            }
        }
        public void Traveler(GameSimulation game)
        {
            Clear();var p=game.Player;var pose=BodyPose.Traveler(p,game.Time);
            var shadow=Piece("shadow","fog",p.Center,p.Feet,40,8,0,1,p.grounded?.7f:.15f,-8);shadow.color=new Color(0,0,0,p.grounded?.7f:.15f);
            if(game.Cape.Nodes!=null)for(int i=0;i<8;i++)
            {
                var capeStart=game.Cape.Nodes[i];var capeEnd=game.Cape.Nodes[i+1];
                float length=Maths.Distance(capeEnd.x-capeStart.x,capeEnd.y-capeStart.y);
                float capeAngle=Mathf.Atan2(capeEnd.y-capeStart.y,capeEnd.x-capeStart.x)-Mathf.PI/2;
                var r=Piece("cape"+i,"cape-cloth",(capeStart.x+capeEnd.x)/2,(capeStart.y+capeEnd.y)/2,9+i*1.4f,length+.8f,capeAngle,1,1,-5);
                r.sprite=art.Slice("cape-cloth",i,8);ArtLibrary.Place(r,(capeStart.x+capeEnd.x)/2,(capeStart.y+capeEnd.y)/2,9+i*1.4f,length+.8f,capeAngle);
            }
            Legs(p,pose,game,false);
            Local(p,pose,"torso","torso",pose.Torso(new Point(0,-5)),28,30,pose.lean,3);
            Local(p,pose,"head","head",pose.Torso(new Point(0,-25)),21,21,pose.lean+pose.rest*.3f,4);
            var shoulder=pose.Torso(new Point(7,-16));var hand=new Point(11,pose.hip.y+8);float angle=.85f;
            var a=p.action;
            if(a!=null&&a.kind=="swing")
            {
                float t=a.time;
                angle=t<.17f?Mathf.Lerp(.85f,a.combo==1?1.2f:-2.15f,Mathf.Sin(t/.17f*Mathf.PI/2)):
                    t<.30f?(a.combo==1?1.2f-(t-.17f)/.13f*2.9f:-1.7f+(t-.17f)/.13f*2.9f):Mathf.Lerp(a.combo==1?-1.7f:1.2f,.85f,Mathf.Clamp01((t-.30f)/.23f));
                hand=new Point(shoulder.x+Mathf.Cos(angle)*18,shoulder.y+Mathf.Sin(angle)*18);
            }
            else if(pose.rest>0)hand=new Point(17,-9);
            else if(a!=null&&a.kind=="dodge")hand=new Point(11,-21);
            else if(p.climbing)hand=new Point(12,-44-Mathf.Sin(game.Time*8)*7);
            var elbow=Joint(shoulder,hand,12,13,1);
            Segment("upper-arm","arm",pose.World(p,shoulder),pose.World(p,elbow),8,0,pose.facing,5);
            Segment("forearm","arm",pose.World(p,elbow),pose.World(p,hand),7,1,pose.facing,6);
            if(!string.IsNullOrEmpty(game.State.equipped.sword))
            {
                if(pose.rest>0||pose.roll!=0||p.climbing){hand=new Point(-10,pose.hip.y+2);angle=-1.95f;}
                Point start=new Point(hand.x+Mathf.Cos(angle)*4,hand.y+Mathf.Sin(angle)*4),tip=new Point(hand.x+Mathf.Cos(angle)*39,hand.y+Mathf.Sin(angle)*39);
                Segment("sword","solid",pose.World(p,start),pose.World(p,tip),2.8f,-1,1,9);parts["sword"].color=new Color(.75f,.8f,.78f);
                Point guardA=new Point(start.x-Mathf.Sin(angle)*6,start.y+Mathf.Cos(angle)*6),guardB=new Point(start.x+Mathf.Sin(angle)*6,start.y-Mathf.Cos(angle)*6);
                Segment("guard","solid",pose.World(p,guardA),pose.World(p,guardB),2,-1,1,10);parts["guard"].color=new Color(.65f,.52f,.3f);
            }
            if(p.invulnerable>0&&Mathf.FloorToInt(game.Time*18)%2==0)
                foreach(var r in parts.Values){var c=r.color;c.a*=.6f;r.color=c;}
        }
        public void Zombie(Enemy z,GameSimulation game)
        {
            Clear();if(Mathf.Abs(z.x-game.Player.x)>1600)return;
            if(z.dead){Corpse(z,game);return;}
            var shadow=Piece("shadow","fog",z.Center,z.Feet,44,8,0,1,.7f,-8);shadow.color=new Color(0,0,0,.7f);
            float dt=lastTime<0?1f/60:Mathf.Clamp(game.Time-lastTime,0,.1f);lastTime=game.Time;
            var attack=z.attack;float weight=AttackWeight(attack);
            float recoil=z.stun>0?Mathf.Sin(Mathf.Clamp01(z.stun/.24f)*Mathf.PI)*-.42f:0;
            smoothedLean=Mathf.Lerp(smoothedLean,.16f+(z.running?.17f:0)+weight*(z.type=="axe"?.55f:.40f)+recoil,1-Mathf.Exp(-dt*18));
            smoothedBob=Mathf.Lerp(smoothedBob,Mathf.Abs(Mathf.Sin(z.phase*Mathf.PI*2))*(z.running?2.8f:1.2f),1-Mathf.Exp(-dt*20));
            var pose=new BodyPose{referenceHeight=74,hip=new Point(-3+weight*10,-29+smoothedBob+Mathf.Abs(weight)*4),lean=smoothedLean,facing=z.facing};
            Legs(z,pose,game,true);
            Local(z,pose,"torso",z.type+"-torso",pose.Torso(new Point(0,-6)),29,35,pose.lean,3);
            Local(z,pose,"head",z.type+"-head",pose.Torso(new Point(4,-29)),21,26,pose.lean-weight*.15f,4);
            var shoulder=pose.Torso(new Point(7,-16));var hand=new Point(21+Mathf.Sin(z.phase*6.28f)*4,-25);
            float wind=attack==null?0:SwordMotion.Ease(attack.time/attack.move.windup);
            if(z.type=="bow")hand=new Point(29,-40);
            var strike=CombatSystem.EnemyStrike(z);
            float weaponAngle=CombatSystem.EnemyWeaponAngle(z);
            if(attack!=null&&attack.move.id!="shot")
            {
                var m=attack.move;float t=attack.time;
                if(z.type=="axe")hand=new Point(shoulder.x+Mathf.Cos(weaponAngle)*22,shoulder.y+Mathf.Sin(weaponAngle)*22);
                else
                {
                    float extension=t<m.windup?-wind*8:t<m.windup+m.active?Mathf.Sin((t-m.windup)/m.active*Mathf.PI)*28:0;
                    hand=new Point(18+extension,-29-extension*.25f);
                }
            }
            float size=z.h/74;
            float axeLength=56*size,axeReach=attack!=null?attack.move.reach:92;
            if(z.type=="axe")hand=new Point(Mathf.Cos(weaponAngle)*(axeReach-axeLength)/size,-z.h*.61f/size+Mathf.Sin(weaponAngle)*(axeReach-axeLength)/size);
            float handDistance=Maths.Distance(hand.x-shoulder.x,hand.y-shoulder.y);
            if(z.type=="fist"&&handDistance>30)hand=new Point(shoulder.x+(hand.x-shoulder.x)*30/handDistance,shoulder.y+(hand.y-shoulder.y)*30/handDistance);
            var elbow=Joint(shoulder,hand,14,16,1);
            Segment("upper-arm","undead-arm",pose.World(z,shoulder),pose.World(z,elbow),9*size,0,z.facing,5);
            Segment("forearm","undead-arm",pose.World(z,elbow),pose.World(z,hand),8*size,1,z.facing,6);
            Point farShoulder=pose.Torso(new Point(-6,-16)),farHand=new Point(8-Mathf.Sin(z.phase*6.28f)*9-weight*14,-26+(z.running?-5:0)-Mathf.Abs(weight)*5);
            if(attack!=null&&attack.move.id=="backhand")
            {
                farHand=new Point(18+Mathf.Max(0,weight)*22,-34-weight*6);
                // The backhand changes the leading arm while the torso reverses its windup.
                Local(z,pose,"torso",z.type+"-torso",pose.Torso(new Point(0,-6)),29,35,pose.lean-weight*.18f,3);
            }
            if(z.type=="bow"&&attack!=null)farHand=new Point(25-wind*20,-40);
            var farElbow=Joint(farShoulder,farHand,14,16,1);
            Segment("far-upper","undead-arm",pose.World(z,farShoulder),pose.World(z,farElbow),8*size,0,z.facing,2);
            Segment("far-lower","undead-arm",pose.World(z,farElbow),pose.World(z,farHand),7*size,1,z.facing,2);
            if(z.type=="axe")
            {
                float distance=axeReach-axeLength*.5f;
                Piece("weapon","cleaver",z.Center+Mathf.Cos(weaponAngle)*distance*z.facing,z.Feet-z.h*.61f+Mathf.Sin(weaponAngle)*distance,15*size,axeLength,(weaponAngle+Mathf.PI/2)*z.facing,z.facing,1,7);
            }
            if(z.type=="bow")
            {
                Local(z,pose,"weapon","bow",new Point(32,-40),13,49,0,7);
                if(attack!=null&&attack.move.id=="shot"&&attack.time<attack.move.windup)Local(z,pose,"nocked","arrow",new Point(25-wind*8,-40),36,5,0,8);
            }
            if(attack!=null&&attack.time<attack.move.windup&&attack.time>attack.move.windup-.22f)
            {Local(z,pose,"tell","glow",hand,12,12,0,9);}
            // The HUD contains the single player health bar; hits read through recoil.
            if(z.burning)
            {
                foreach(var part in parts.Values)if(part.enabled&&part.name!="shadow")part.color*=new Color(1,.62f,.40f,1);
                for(int i=0;i<5;i++)
                {
                    float age=Mathf.Repeat(game.Time*.6f+i*.21f,1);
                    var cinder=Piece("cinder-"+i,"solid",z.Center+Mathf.Sin(i*3+age*5)*18,z.Feet-15-age*z.h,2,4,0,1,1,12);
                    cinder.color=new Color(1,.32f,.025f,Mathf.Sin(age*Mathf.PI));
                }
            }
        }
        static float AttackWeight(EnemyAttack a)
        {
            if(a==null)return 0;var m=a.move;
            if(a.time<m.windup)return -.45f*SwordMotion.Ease(a.time/m.windup);
            if(a.time<m.windup+m.active)return Mathf.Lerp(-.45f,1,SwordMotion.Ease((a.time-m.windup)/m.active));
            return 1-SwordMotion.Ease((a.time-m.windup-m.active)/m.recovery);
        }
        void Corpse(Enemy z,GameSimulation game)
        {
            if(z.corpse==null||z.deathTime>1.6f)return;var n=z.corpse;
            float fade=1-SwordMotion.Ease((z.deathTime-.12f)/.9f),size=z.h/82;
            for(int i=0;i<4;i++)
            {var a=n[i<2?1:2];var b=n[i+3];Segment("dead-limb"+i,i<2?"undead-arm":"undead-leg",new Point(a.x,a.y),new Point(b.x,b.y),(i<2?8:10)*size);}
            float angle=Mathf.Atan2(n[1].y-n[2].y,n[1].x-n[2].x)+Mathf.PI/2;
            Piece("dead-torso",z.type+"-torso",(n[1].x+n[2].x)/2,(n[1].y+n[2].y)/2,28*size,31*size,angle,z.facing,.8f,3);
            Piece("dead-head",z.type+"-head",n[0].x,n[0].y,19*size,23*size,angle,z.facing,.8f,4);
            foreach(var part in parts.Values)if(part.enabled){var c=part.color;c.a*=fade;part.color=c;}
            for(int i=0;i<12;i++)
            {
                float life=Mathf.Clamp01((z.deathTime-i*.025f)/1.1f);
                float flow=SwordMotion.Ease((z.deathTime-.45f)/.8f);
                float x=Mathf.Lerp(n[i%7].x+Mathf.Sin(i*2.4f+life*4)*15,game.Player.Center,flow);
                float y=Mathf.Lerp(n[i%7].y-life*65,game.Player.y+game.Player.h*.48f,flow);
                float alpha=Mathf.Sin(life*Mathf.PI)*.65f;
                var mote=Piece("will-mote"+i,"fog",x,y,9+life*16,13+life*26,0,1,alpha,12);
                mote.color=new Color(.30f,.64f,1,alpha);
            }
        }
        public void Dispose(){UnityEngine.Object.Destroy(root.gameObject);}
    }
}
