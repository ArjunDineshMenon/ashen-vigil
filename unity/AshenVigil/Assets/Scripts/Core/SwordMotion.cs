using System;

namespace AshenVigil.Core
{
    public sealed class SwordMove
    {
        public readonly string id;
        public readonly float windup,active,recovery,from,ready,to,reach,damage,drive;
        public SwordMove(string id,float windup,float active,float recovery,float from,float ready,float to,float reach,float damage,float drive)
        {this.id=id;this.windup=windup;this.active=active;this.recovery=recovery;this.from=from;this.ready=ready;this.to=to;this.reach=reach;this.damage=damage;this.drive=drive;}
        public float Duration {get{return windup+active+recovery;}}
    }
    // Presentation and collision share one authored blade path and timing definition.
    public static class SwordMotion
    {
        public static readonly SwordMove[] Moves={
            new SwordMove("diagonal",.17f,.14f,.23f,.45f,-2.0f,1.05f,84,1,100),
            new SwordMove("return",.14f,.15f,.20f,1.05f,1.4f,-1.5f,84,1.12f,85),
            new SwordMove("turning-cut",.24f,.18f,.30f,-1.5f,-2.5f,1.55f,96,1.45f,150),
            new SwordMove("overhead",.30f,.17f,.36f,.45f,-1.85f,1.4f,94,1.5f,90),
            new SwordMove("low-sweep",.20f,.15f,.26f,.45f,-.5f,.9f,92,1.1f,120),
            new SwordMove("air-cut",.14f,.18f,.23f,.45f,-1.9f,1.3f,86,1.1f,0)
        };
        public static SwordMove Get(ActionState a){return Moves[Math.Max(0,Math.Min(Moves.Length-1,a.move))];}
        public static float Ease(float t){t=Maths.Clamp(t,0,1);return t*t*t*(t*(t*6-15)+10);}
        public static bool Active(ActionState a){if(a==null||a.kind!="swing")return false;var m=Get(a);return a.time>=m.windup&&a.time<m.windup+m.active;}
        public static float Angle(ActionState a)
        {
            var m=Get(a);float t=a.time;
            if(t<m.windup)return Maths.Lerp(m.from,m.ready,Ease(t/m.windup));
            if(t<m.windup+m.active)return Maths.Lerp(m.ready,m.to,Ease((t-m.windup)/m.active));
            return Maths.Lerp(m.to,.45f,Ease((t-m.windup-m.active)/m.recovery));
        }
        public static float Effort(ActionState a)
        {
            if(a==null||a.kind!="swing")return 0;var m=Get(a);
            if(a.time<m.windup)return -Ease(a.time/m.windup)*.55f;
            if(a.time<m.windup+m.active)return Maths.Lerp(-.55f,1,Ease((a.time-m.windup)/m.active));
            return 1-Ease((a.time-m.windup-m.active)/m.recovery);
        }
        public static float OriginHeight(Body p){return p.h*(p.action!=null&&p.action.move==4?.36f:.60f);}
    }
}
