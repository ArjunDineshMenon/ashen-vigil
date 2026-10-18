using System;
namespace AshenVigil.Core
{
    public struct BodyPose
    {
        public float rest,lean,roll;
        public Point hip;
        public int facing;
        public static Point Rotate(Point p,float angle)
        {float c=Maths.Cos(angle),s=Maths.Sin(angle);return new Point(p.x*c-p.y*s,p.x*s+p.y*c);}
        public Point World(Body p,Point local)
        {
            if(roll!=0){local.y+=20;local=Rotate(local,roll);local.y-=20;}
            float size=p.h/54;
            return new Point(p.Center+local.x*facing*size,p.Feet+local.y*size);
        }
        public Point Torso(Point local)
        {var q=Rotate(local,lean);return new Point(hip.x+q.x,hip.y+q.y);}
        public Point CapeAnchor(Body p){return World(p,Torso(new Point(-8,-18)));}
        public static BodyPose Traveler(Body p,float time)
        {
            float rest=0;if(p.action!=null&&p.action.kind=="rest")
            {float t=p.action.time,n=Maths.Clamp(t<.65f?t/.65f:1-Math.Max(0,t-1.8f)/.65f,0,1);rest=n*n*(3-2*n);}
            bool roll=p.action!=null&&p.action.kind=="dodge"&&p.weave<=0;
            var a=p.action;float attackLean=0;
            if(a!=null&&a.kind=="swing")attackLean=a.time<.17f?-.2f*a.time/.17f:a.time<.30f?-.2f+.5f*(a.time-.17f)/.13f:.3f*(1-Maths.Clamp((a.time-.30f)/.23f,0,1));
            float weave=p.weave>0?Maths.Sin((float)Math.PI*p.weave/.12f):0;
            float bob=p.grounded&&Math.Abs(p.vx)>12&&a==null?Maths.Cos(p.phase*(float)Math.PI*4)*1.3f:Maths.Sin(time*2.1f)*.45f;
            return new BodyPose{rest=rest,facing=a!=null&&a.kind=="swing"?a.facing:p.facing,
                roll=roll?a.time/.32f*(float)Math.PI*2:0,
                hip=new Point(rest*5+weave*7,roll?-20:-27+rest*15+bob+weave*11+p.land*12),
                lean=p.lean*p.facing+rest*.68f+(roll?.6f:0)+attackLean-weave*.6f};
        }
    }
}
