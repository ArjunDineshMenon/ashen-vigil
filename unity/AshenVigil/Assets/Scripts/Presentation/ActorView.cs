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
        public ActorView(Transform parent,ArtLibrary art,string name,int order)
        {this.art=art;this.order=order;root=new GameObject(name).transform;root.SetParent(parent);}
        void Clear(){foreach(var r in parts.Values)r.enabled=false;}
        SpriteRenderer Piece(string key,string sprite,float x,float y,float w,float h,float rotation=0,int face=1,float alpha=1,int layer=0)
        {
            SpriteRenderer r;if(!parts.TryGetValue(key,out r)){r=art.Create(root,key,sprite,order+layer);parts.Add(key,r);}
            r.enabled=true;r.sprite=art.Get(sprite);r.color=new Color(1,1,1,alpha);ArtLibrary.Place(r,x,y,w,h,rotation,face);return r;
        }
        void Local(Body p,BodyPose pose,string key,string sprite,Point pos,float w,float h,float angle=0,int layer=0,float alpha=1)
        {Point q=pose.World(p,pos);Piece(key,sprite,q.x,q.y,w,h,(pose.roll+angle)*pose.facing,pose.facing,alpha,layer);}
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
            bool rolling=p.action!=null&&p.action.kind=="dodge"&&p.weave<=0;
            for(int i=0;i<2;i++)
            {
                float cycle=Mathf.Repeat(p.phase+i*.5f,1),x=i==0?-6:6,y=-1;
                if(p.grounded&&Mathf.Abs(p.vx)>12&&p.action==null)
                {x=Mathf.Cos(cycle*Mathf.PI*2)*21;y=-Mathf.Max(0,Mathf.Sin(cycle*Mathf.PI*2))*(Mathf.Abs(p.vx)>240?16:10);}
                if(p.grounded)y+=Foot(game,p.Center+x*pose.facing,p.Feet)-p.Feet;
                if(!p.grounded){x=i==0?-9:13;y=p.vy<0?(i==0?-16:-9):-5;}
                if(pose.rest>0){x=i==0?-13:17;y=-1;}
                if(rolling){x=i==0?-14:12;y=-12;}
                if(p.climbing){x=i==0?-8:9;y=-8-(Mathf.Sin(game.Time*8+i*Mathf.PI)+1)*9;}
                var foot=new Point(x,y);var hip=new Point(pose.hip.x+(i==0?-3:3),pose.hip.y);
                var knee=pose.rest>0?new Point(i==0?-1:16,-3):Joint(hip,foot,17,18,-1);
                string id=undead?"undead-leg":"leg";
                Segment("thigh"+i,id,pose.World(p,hip),pose.World(p,knee),9,0,pose.facing,i);
                Segment("calf"+i,id,pose.World(p,knee),pose.World(p,foot),8,1,pose.facing,i);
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
            if(z.dead){Corpse(z);return;}
            var shadow=Piece("shadow","fog",z.Center,z.Feet,44,8,0,1,.7f,-8);shadow.color=new Color(0,0,0,.7f);
            var pose=new BodyPose{hip=new Point(-3,-29+Mathf.Sin(z.phase*Mathf.PI*4)*1.2f),lean=.2f+Mathf.Sin(game.Time*1.7f+z.home)*.035f+(z.stun>0?-.35f:0),facing=z.facing};
            Legs(z,pose,game,true);
            Local(z,pose,"torso",z.type+"-torso",pose.Torso(new Point(0,-6)),29,35,pose.lean,3);
            Local(z,pose,"head",z.type+"-head",pose.Torso(new Point(4,-29)),21,26,pose.lean,4);
            var shoulder=new Point(7,-45);var hand=new Point(21+Mathf.Sin(z.phase*6.28f)*4,-25);
            var attack=z.attack;float wind=attack==null?0:Mathf.Min(1,attack.time/attack.move.windup);
            if(z.type=="bow")hand=new Point(29,-40);
            var strike=CombatSystem.EnemyStrike(z);
            if(attack!=null&&attack.move.id!="shot")
            {
                if(strike.HasValue){var s=strike.Value;hand=z.type=="axe"?new Point(Mathf.Min(31,(s.ex-z.Center)*z.facing*.6f),Mathf.Clamp(s.ey-z.Feet,-65,-18)):new Point((s.ex-z.Center)*z.facing,s.ey-z.Feet);}
                else if(attack.time<attack.move.windup)hand=new Point(z.type=="axe"?-5-wind*6:13-wind*15,z.type=="axe"?-45-wind*20:-31);
            }
            var elbow=Joint(shoulder,hand,14,16,1);
            Segment("upper-arm","undead-arm",pose.World(z,shoulder),pose.World(z,elbow),9,0,z.facing,5);
            Segment("forearm","undead-arm",pose.World(z,elbow),pose.World(z,hand),8,1,z.facing,6);
            Segment("far-arm","undead-arm",pose.World(z,new Point(-6,-43)),pose.World(z,new Point(16,-30)),7,-1,z.facing,2);
            if(z.type=="axe")
            {
                float angle=strike.HasValue?Mathf.Atan2(strike.Value.ey-strike.Value.y,(strike.Value.ex-strike.Value.x)*z.facing):attack!=null?-1.8f-wind*.4f:.6f;
                Local(z,pose,"weapon","cleaver",new Point(hand.x+Mathf.Cos(angle)*15,hand.y+Mathf.Sin(angle)*15),14,42,angle+Mathf.PI/2,7);
            }
            if(z.type=="bow")
            {
                Local(z,pose,"weapon","bow",new Point(32,-40),13,49,0,7);
                if(attack!=null&&attack.move.id=="shot"&&attack.time<attack.move.windup)Local(z,pose,"nocked","arrow",new Point(25-wind*8,-40),36,5,0,8);
            }
            if(attack!=null&&attack.time<attack.move.windup&&attack.time>attack.move.windup-.22f)
            {Local(z,pose,"tell","glow",hand,12,12,0,9);}
            if(z.health<z.maxHealth||attack!=null)
            {
                var r=Piece("health-bg","solid",z.Center,z.y-14,42,3,0,1,1,10);r.color=new Color(.09f,.07f,.05f);
                r=Piece("health","solid",z.Center-21+21*z.health/z.maxHealth,z.y-14,42*z.health/z.maxHealth,2,0,1,1,11);r.color=new Color(.6f,.29f,.2f);
            }
        }
        void Corpse(Enemy z)
        {
            if(z.corpse==null)return;var n=z.corpse;
            for(int i=0;i<4;i++)
            {var a=n[i<2?1:2];var b=n[i+3];Segment("dead-limb"+i,i<2?"undead-arm":"undead-leg",new Point(a.x,a.y),new Point(b.x,b.y),i<2?8:10);}
            float angle=Mathf.Atan2(n[1].y-n[2].y,n[1].x-n[2].x)+Mathf.PI/2;
            Piece("dead-torso",z.type+"-torso",(n[1].x+n[2].x)/2,(n[1].y+n[2].y)/2,28,31,angle,z.facing,.8f,3);
            Piece("dead-head",z.type+"-head",n[0].x,n[0].y,19,23,angle,z.facing,.8f,4);
        }
        public void Dispose(){UnityEngine.Object.Destroy(root.gameObject);}
    }
}
