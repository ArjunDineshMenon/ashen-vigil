using System;
using System.Collections.Generic;

namespace AshenVigil.Core
{
    public class ClothNode
    {
        public float x,y,px,py;
        public ClothNode(float x,float y){this.x=px=x;this.y=py=y;}
        public void Integrate(float dt,float ax,float ay,float damping)
        {float vx=(x-px)*damping,vy=(y-py)*damping;px=x;py=y;x+=vx+ax*dt*dt;y+=vy+ay*dt*dt;}
        public static void Constrain(ClothNode a,ClothNode b,float length,bool pin)
        {
            float dx=b.x-a.x,dy=b.y-a.y,d=Math.Max(.001f,Maths.Distance(dx,dy)),k=(d-length)/d;
            if(!pin){a.x+=dx*k*.5f;a.y+=dy*k*.5f;}b.x-=dx*k*(pin?1:.5f);b.y-=dy*k*(pin?1:.5f);
        }
        public void Ground(List<Surface> solids,float margin,float tolerance)
        {foreach(var s in solids)if(x>=s.x&&x<=s.x+s.w){float top=s.Height(x);if(y>top-margin&&py<=top+tolerance){y=top-margin;px=x-(x-px)*.6f;}}}
    }
    public sealed class ClothSimulation
    {
        public ClothNode[] Nodes;
        public void Update(float dt,float time,Body p,Point anchor,List<Surface> solids)
        {
            float size=p.h/54;
            if(Nodes==null||Maths.Distance(Nodes[0].x-anchor.x,Nodes[0].y-anchor.y)>140)
            {Nodes=new ClothNode[9];for(int i=0;i<9;i++)Nodes[i]=new ClothNode(anchor.x-i*p.facing*1.2f*size,anchor.y+i*4.4f*size);}
            for(int i=1;i<9;i++)Nodes[i].Integrate(dt,Maths.Sin(time*2.8f+i*.65f)*65-p.vx*1.7f,470,.975f);
            for(int pass=0;pass<7;pass++)
            {
                Nodes[0].x=Nodes[0].px=anchor.x;Nodes[0].y=Nodes[0].py=anchor.y;
                for(int i=1;i<9;i++)
                {
                    ClothNode.Constrain(Nodes[i-1],Nodes[i],4.6f*size,i==1);var n=Nodes[i];
                    if(p.action==null&&n.y<p.Feet-10){float back=p.Center-p.facing*6;n.x=p.facing>0?Math.Min(n.x,back):Math.Max(n.x,back);}
                    n.Ground(solids,1,8);
                }
            }
            for(int i=1;i<9;i++)
            {
                var a=Nodes[i-1];var b=Nodes[i];float dx=b.x-a.x,dy=b.y-a.y,d=Maths.Distance(dx,dy);
                if(d>5.2f*size){float x=a.x+dx/d*5.2f*size,y=a.y+dy/d*5.2f*size;b.px+=x-b.x;b.py+=y-b.y;b.x=x;b.y=y;}
            }
        }
    }
}
