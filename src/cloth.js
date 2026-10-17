import { travelerBody } from "./motion.js";
import { surfaceHeight } from "./terrain.js";

export function capeAnchor(p,time=0) {
  const {roll,lean,hip,facing}=travelerBody(p,time);
  let x=hip.x-8*Math.cos(lean)+18*Math.sin(lean), y=hip.y-8*Math.sin(lean)-18*Math.cos(lean);
  if (roll) {
    const a = p.action.time / .32 * Math.PI * 2, dy = y + 20;
    [x, y] = [x * Math.cos(a) - dy * Math.sin(a), x * Math.sin(a) + dy * Math.cos(a) - 20];
  }
  return { x: p.x + p.w / 2 + x * facing, y: p.y + p.h + y };
}
export function updateCape(p, dt, time, solids) {
  const anchor = capeAnchor(p,time);
  if (!p.cape || Math.hypot(p.cape[0].x - anchor.x, p.cape[0].y - anchor.y) > 140)
    p.cape = Array.from({length:9},(_,i)=>({x:anchor.x-i*p.facing*1.2,y:anchor.y+i*4.4,
      px:anchor.x-i*p.facing*1.2,py:anchor.y+i*4.4}));
  const nodes = p.cape;
  for (let i=1;i<nodes.length;i++) {
    const n=nodes[i], vx=(n.x-n.px)*.975, vy=(n.y-n.py)*.975;
    n.px=n.x;n.py=n.y;
    n.x+=vx+(Math.sin(time*2.8+i*.65)*65-p.vx*1.7)*dt*dt;
    n.y+=vy+470*dt*dt;
  }
  for (let pass=0;pass<7;pass++) {
    Object.assign(nodes[0],{x:anchor.x,y:anchor.y,px:anchor.x,py:anchor.y});
    for (let i=1;i<nodes.length;i++) {
      const a=nodes[i-1],b=nodes[i],dx=b.x-a.x,dy=b.y-a.y,d=Math.hypot(dx,dy)||1;
      const correction=(d-4.6)/d;
      if(i>1){a.x+=dx*correction*.5;a.y+=dy*correction*.5;}
      b.x-=dx*correction*(i===1?1:.5);b.y-=dy*correction*(i===1?1:.5);
      // Cloth stays behind the torso and above nearby terrain.
      if(!p.action && b.y<p.y+p.h-10) {
        const back=p.x+p.w/2-p.facing*6;
        b.x=p.facing>0?Math.min(b.x,back):Math.max(b.x,back);
      }
      for(const s of solids) if(b.x>=s.x&&b.x<=s.x+s.w) {
        const y=surfaceHeight(s,b.x);
        if(b.y>y-1&&b.py<=y+8){b.y=y-1;b.px=b.x-(b.x-b.px)*.6;}
      }
    }
  }
  // Anchor and length take priority when a roll briefly traps cloth against a wall.
  // A final outward pass prevents a collision projection from stretching the mesh.
  for(let i=1;i<nodes.length;i++) {
    const a=nodes[i-1],b=nodes[i],dx=b.x-a.x,dy=b.y-a.y,d=Math.hypot(dx,dy);
    if(d>5.2){const x=a.x+dx/d*5.2,y=a.y+dy/d*5.2;b.px+=x-b.x;b.py+=y-b.y;b.x=x;b.y=y;}
  }
}
export function drawCape(r,p) {
  if(!p.cape || !r.assets.rects["cape-cloth"])return;
  const c=r.ctx,a=r.assets,rect=a.rects["cape-cloth"],image=a.images.undead;
  c.save();
  for(let i=0;i<p.cape.length-1;i++) {
    const n=p.cape[i],b=p.cape[i+1],dx=b.x-n.x,dy=b.y-n.y,len=Math.hypot(dx,dy),width=9+i*1.4;
    c.save();c.translate(n.x,n.y);c.rotate(Math.atan2(dy,dx)-Math.PI/2);
    c.drawImage(image,rect[0],rect[1]+rect[3]*i/8,rect[2],rect[3]/8,-width/2,-.4,width,len+.8);
    c.restore();
  }
  c.restore();
}
