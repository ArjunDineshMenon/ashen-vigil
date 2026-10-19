using System;

namespace AshenVigil.Core
{
    public sealed class SwordMove
    {
        public readonly string id;
        public readonly float windup,active,recovery,from,ready,to,reach,damage,drive,height,crouch,twist;
        public SwordMove(string id,float windup,float active,float recovery,float from,float ready,float to,float reach,float damage,float drive,float height=.60f,float crouch=0,float twist=20)
        {this.id=id;this.windup=windup;this.active=active;this.recovery=recovery;this.from=from;this.ready=ready;this.to=to;this.reach=reach;this.damage=damage;this.drive=drive;this.height=height;this.crouch=crouch;this.twist=twist;}
        public float Duration {get{return windup+active+recovery;}}
    }
    // Presentation and collision share one authored blade path and timing definition.
    public static class SwordMotion
    {
        public static readonly SwordMove[] Moves={
            new SwordMove("cross-cut",.20f,.18f,.26f,.45f,-1.15f,.95f,84,1,125,.60f,.07f,52),
            new SwordMove("return-cut",.19f,.18f,.24f,.45f,1.1f,-1.05f,88,1.12f,110,.57f,.08f,-56),
            new SwordMove("leaping-cleave",.43f,.24f,.42f,.45f,-1.85f,1.35f,106,1.45f,145,.60f,.05f,38),
            new SwordMove("rising-guard",.23f,.19f,.24f,.45f,-.30f,-2.4f,100,1.05f,45,.76f,0,-20),
            new SwordMove("ankle-cut",.22f,.17f,.25f,.45f,-.20f,.28f,91,1,80,.28f,.17f,24),
            new SwordMove("air-cut",.14f,.18f,.23f,.45f,-1.9f,1.3f,86,1.1f,0),
            new SwordMove("sky-return",.19f,.18f,.25f,.45f,-2.5f,-.48f,106,1.15f,30,.79f,0,28),
            new SwordMove("sky-piercer",.29f,.21f,.38f,.45f,-2.05f,-1.05f,119,1.5f,40,.81f,0,-32),
            new SwordMove("shin-return",.18f,.18f,.24f,.45f,.35f,-.24f,96,1.1f,65,.29f,.18f,-28),
            new SwordMove("reaping-sweep",.28f,.23f,.36f,.45f,-.28f,.44f,104,1.4f,110,.27f,.20f,40)
        };
        static readonly int[][] Chains={new[]{0,1,2},new[]{3,6,7},new[]{4,8,9},new[]{5}};
        public static int ChainMove(int family,int combo){var chain=Chains[Math.Max(0,Math.Min(3,family))];return chain[Math.Max(0,Math.Min(chain.Length-1,combo))];}
        public static bool CanChain(ActionState a){return a.combo<Chains[Math.Max(0,Math.Min(3,a.family))].Length-1;}
        public static SwordMove Get(ActionState a){return Moves[Math.Max(0,Math.Min(Moves.Length-1,a.move))];}
        public static float Ease(float t){t=Maths.Clamp(t,0,1);return t*t*t*(t*(t*6-15)+10);}
        public static bool Active(ActionState a){if(a==null||a.kind!="swing")return false;var m=Get(a);return a.time>=m.windup&&a.time<m.windup+m.active;}
        public static float Angle(ActionState a)
        {
            var m=Get(a);float t=a.time;
            if(t<m.windup)return Maths.Lerp(a.entryAngle,m.ready,Ease(t/m.windup));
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
        public static bool Leap(ActionState a){return a!=null&&a.kind=="swing"&&a.move==2;}
        // The hilt travels with the weight transfer instead of rotating about a fixed wrist point.
        public static Point Origin(Body p)
        {
            var a=p.action;float effort=Effort(a),x=0;
            if(a!=null&&a.kind=="swing")x=p.h*(.04f+effort*.13f);
            int face=a!=null?a.facing:p.facing;
            return new Point(p.Center+face*x,p.Feet-OriginHeight(p));
        }
        public static float Compression(ActionState a)
        {
            if(a==null||a.kind!="swing")return 0;
            if(Leap(a)&&!a.launched)return .16f*Ease(a.time/.16f);
            return Get(a).crouch*(.6f+Math.Abs(Effort(a))*.4f);
        }
        public static float OriginHeight(Body p){return p.h*(p.action!=null&&p.action.kind=="swing"?Get(p.action).height:.60f);}
    }
}
