import { platforms, objects } from "./world.js";
import { surfaceHeight, surfaceSlope, MAX_WALKABLE_SLOPE } from "./terrain.js";
import { swordStrike } from "./actions.js";
import { updateMotion } from "./motion.js";

export const PERFECT = { start:.015, end:.115, duration:.12 };
export const MOVES = {
  jab:{windup:.48,active:.13,recovery:.62,reach:38,damage:12,lunge:85},
  lunge:{windup:.76,active:.18,recovery:.8,reach:42,damage:18,lunge:210},
  cleave:{windup:.85,active:.18,recovery:.9,reach:74,damage:25,lunge:65},
  sweep:{windup:.65,active:.2,recovery:.85,reach:76,damage:21,lunge:95},
  shot:{windup:1.1,active:.05,recovery:1.15,reach:620,damage:16,lunge:0},
  shove:{windup:.55,active:.14,recovery:.8,reach:36,damage:10,lunge:80},
};
export const ENCOUNTERS = [
  ["watchman-stray","fist",2530,640], ["grounds-revenant","axe",7090,640],
  ["grounds-hunter","bow",7750,640], ["ossuary-stray","fist",10010,1185],
  ["ossuary-revenant","axe",10880,1260], ["ossuary-hunter","bow",11720,1380],
  ["hall-stray","fist",14500,1460], ["hall-revenant","axe",15430,1460],
  ["hall-hunter","bow",16600,1460],
];
export function makeZombie(id,type,x,floor) {
  const s=platforms.filter(s=>x>=s.x&&x<=s.x+s.w).sort((a,b)=>Math.abs(surfaceHeight(a,x)-floor)-Math.abs(surfaceHeight(b,x)-floor))[0];
  const health=type==="axe"?110:type==="bow"?65:80;
  return {id,type,x,y:(s?surfaceHeight(s,x):floor)-62,w:28,h:62,vx:0,vy:0,facing:-1,
    home:x,homeY:floor,health,maxHealth:health,grounded:true,jumps:0,land:0,landingSpeed:0,
    cooldown:1,attack:null,serial:0,stun:0,hitFlash:0,dead:false,deathTime:0,motion:null};
}
export function resetCombat(game) {
  game.enemies=ENCOUNTERS.map(args=>makeZombie(...args));game.arrows=[];
}
export function sanctuary(p) {
  return p.x<2350 || objects.some(o=>o.type==="flame"&&Math.abs(o.x-p.x-p.w/2)<175&&Math.abs(o.y-p.y-p.h)<100);
}
export function segmentBox(ax,ay,bx,by,box,pad=0) {
  return segmentFraction(ax,ay,bx,by,box,pad)!==null;
}
function segmentFraction(ax,ay,bx,by,box,pad=0) {
  let lo=0,hi=1;const dx=bx-ax,dy=by-ay;
  for(const [start,d,min,max] of [[ax,dx,box.x-pad,box.x+box.w+pad],[ay,dy,box.y-pad,box.y+box.h+pad]]) {
    if(Math.abs(d)<1e-9){if(start<min||start>max)return null;continue;}
    let a=(min-start)/d,b=(max-start)/d;if(a>b)[a,b]=[b,a];
    lo=Math.max(lo,a);hi=Math.min(hi,b);if(lo>hi)return null;
  }return lo;
}
export function wallBetween(ax,ay,bx,by,solids) {
  return terrainHit(ax,ay,bx,by,solids)!==null;
}
function terrainHit(ax,ay,bx,by,solids) {
  let first=Infinity;
  for(const s of solids){
    if(!s.surface){const t=segmentFraction(ax,ay,bx,by,s);if(t!==null)first=Math.min(first,t);continue;}
    if(ax>=s.x&&ax<=s.x+s.w&&ay>=surfaceHeight(s,ax)&&ay<=s.y+s.h){first=0;continue;}
    const points=s.surface.map(([x,y])=>[s.x+x,s.y+y]);points.push([s.x+s.w,s.y+s.h],[s.x,s.y+s.h]);
    for(let i=0;i<points.length;i++){
      const [cx,cy]=points[i],[ex,ey]=points[(i+1)%points.length],dx=bx-ax,dy=by-ay,ux=ex-cx,uy=ey-cy,den=dx*uy-dy*ux;
      if(Math.abs(den)<1e-9)continue;
      const t=((cx-ax)*uy-(cy-ay)*ux)/den,v=((cx-ax)*dy-(cy-ay)*dx)/den;
      if(t>=0&&t<=1&&v>=0&&v<=1)first=Math.min(first,t);
    }
  }return first===Infinity?null:first;
}
export function receiveAttack(game,id,damage,direction) {
  const p=game.player;
  if(p.weave?.attackId===id && p.weave.remaining>0)return "evaded";
  if(p.invulnerable>0)return "blocked";
  const a=p.action;
  if(a?.kind==="dodge"&&!a.perfectUsed&&a.time>=PERFECT.start&&a.time<=PERFECT.end) {
    a.perfectUsed=true;p.weave={attackId:id,remaining:PERFECT.duration,direction};
    game.emit("perfect-dodge");return "evaded";
  }
  game.damage(Math.round(damage*(game.state.equipped.armor ? .85 : 1)));
  // Horizontal impulse is resolved by the normal terrain controller next tick.
  if(game.player===p){p.knockback=direction*150;p.vy=Math.min(p.vy,-95);p.grounded=false;}
  return "hit";
}
export function startZombieAttack(z,move,player) {
  z.attack={move,time:0,id:`${z.id}:${++z.serial}`,facing:z.facing,hit:false,released:false,
    targetX:player.x+player.w/2,targetY:player.y+player.h*.45};
}
export function zombieStrike(z) {
  const a=z.attack;if(!a)return null;const m=MOVES[a.move];
  if(a.move==="shot"||a.time<m.windup||a.time>=m.windup+m.active)return null;
  const t=(a.time-m.windup)/m.active;
  const angle=a.move==="cleave"?-1.6+t*2.5:a.move==="sweep"?-.6+t*1.2:0;
  const reach=m.reach*(a.move==="jab"||a.move==="shove"?(.6+.4*Math.sin(t*Math.PI)):1);
  const x=z.x+z.w/2,y=z.y+23;
  return {x,y,ex:x+Math.cos(angle)*reach*a.facing,ey:y+Math.sin(angle)*reach,pad:a.move==="cleave"?10:7};
}
function moveBody(z,dt,solids) {
  const oldX=z.x,oldY=z.y,feet=oldY+z.h,was=z.grounded;
  z.vy=Math.min(1000,z.vy+1850*dt);z.x+=z.vx*dt;
  if(was){const s=solids.find(s=>z.x+14>=s.x&&z.x+14<=s.x+s.w&&Math.abs(surfaceHeight(s,oldX+14)-feet)<3&&Math.abs(surfaceSlope(s,z.x+14))<=MAX_WALKABLE_SLOPE);
    if(s&&Math.abs(surfaceHeight(s,z.x+14)-feet)<=Math.abs(z.x-oldX)*MAX_WALKABLE_SLOPE+3)z.y=surfaceHeight(s,z.x+14)-z.h;}
  for(const s of solids)if(!s.oneWay&&z.x+z.w>s.x&&z.x<s.x+s.w&&z.y+z.h>surfaceHeight(s,z.x+14)+.05&&z.y<s.y+s.h){z.x=oldX;z.vx=0;}
  z.y+=z.vy*dt;z.grounded=false;
  for(const s of solids)if(z.x+z.w>s.x&&z.x<s.x+s.w){const top=surfaceHeight(s,z.x+14);
    if(z.vy>=0&&z.y+z.h>=top&&feet<=top+12){z.y=top-z.h;z.vy=0;z.grounded=true;}}
  updateMotion(z,dt,oldX,was,solids);
}
function collapse(z,direction) {
  z.dead=true;z.attack=null;
  const x=z.x+14,y=z.y;
  const points=[[0,9],[0,26],[0,43],[-17,36],[21,34],[-9,61],[11,61]];
  z.ragdoll=points.map(([dx,dy],i)=>({x:x+dx,y:y+dy,px:x+dx-direction*(1.2+i*.1),py:y+dy+1}));
  z.links=[[0,1,17],[1,2,17],[1,3,21],[1,4,24],[2,5,21],[2,6,21],[3,4,35],[5,6,19]];
}
function corpseStep(z,dt,solids) {
  z.deathTime+=dt;if(z.deathTime>4)return;
  for(const n of z.ragdoll){const vx=(n.x-n.px)*.98,vy=(n.y-n.py)*.98;n.px=n.x;n.py=n.y;n.x+=vx;n.y+=vy+1100*dt*dt;}
  for(let pass=0;pass<6;pass++){
    for(const [i,j,len]of z.links){const a=z.ragdoll[i],b=z.ragdoll[j],dx=b.x-a.x,dy=b.y-a.y,d=Math.hypot(dx,dy)||1,k=(d-len)/d*.5;a.x+=dx*k;a.y+=dy*k;b.x-=dx*k;b.y-=dy*k;}
    for(const n of z.ragdoll)for(const s of solids)if(n.x>=s.x&&n.x<=s.x+s.w){const top=surfaceHeight(s,n.x);if(n.y>top-2&&n.py<=top+15){n.y=top-2;n.px=n.x-(n.x-n.px)*.6;}}
  }
}
function hurtZombie(game,z,damage,direction) {
  z.health=Math.max(0,z.health-damage);z.hitFlash=.12;z.stun=.3;z.vx=direction*170;z.vy=-100;z.grounded=false;z.attack=null;
  game.burst(z.x+14,z.y+24,7,"#796656");game.emit("enemy-hit");
  if(!z.health){collapse(z,direction);game.emit("enemy-killed",{id:z.id});}
}
export function updateCombat(game,dt,solids) {
  if(!game.enemies)return;
  const p=game.player;
  if(p.weave){p.weave.remaining-=dt;if(p.weave.remaining<=0)p.weave=null;}
  const safe=sanctuary(p), blade=swordStrike(p);
  if(blade){p.action.hitEnemies ||= new Set();
    for(const z of game.enemies)if(!z.dead&&!p.action.hitEnemies.has(z.id)&&segmentBox(blade.x,blade.y,blade.x+Math.cos(blade.angle)*blade.reach*blade.facing,blade.y+Math.sin(blade.angle)*blade.reach,z,5)&&!wallBetween(blade.x,blade.y,z.x+14,z.y+24,solids)){
      p.action.hitEnemies.add(z.id);hurtZombie(game,z,(game.state.equipped.sword==="pilgrim-sword"?48:34)+(p.action.combo?10:0),blade.facing);}}
  for(const z of game.enemies){
    if(Math.abs(z.x-p.x)>1400)continue;
    if(z.dead){corpseStep(z,dt,solids);continue;}
    z.hitFlash=Math.max(0,z.hitFlash-dt);z.stun=Math.max(0,z.stun-dt);z.cooldown=Math.max(0,z.cooldown-dt);
    const dx=p.x+p.w/2-z.x-z.w/2,dy=p.y+p.h-z.y-z.h;
    const visible=!safe&&Math.abs(dx)<(z.type==="bow"?640:450)&&Math.abs(dy)<110&&Math.abs(p.x-z.home)<650&&!wallBetween(z.x+14,z.y+20,p.x+13,p.y+25,solids);
    if(safe){z.attack=null;}
    if(z.stun>0){z.vx*=Math.exp(-dt*4);}
    else if(z.attack){
      const a=z.attack,m=MOVES[a.move];a.time+=dt;
      if(a.move==="shot"&&a.time<m.windup-.24){a.targetX=p.x+13;a.targetY=p.y+24;}
      z.vx=a.time>=m.windup&&a.time<m.windup+m.active?m.lunge*a.facing:0;
      if(a.move==="shot"&&!a.released&&a.time>=m.windup){
        a.released=true;
        const x=z.x+14+a.facing*25,y=z.y+22,flight=Math.max(.12,Math.abs(a.targetX-x)/520);
        if(game.arrows.length<24)game.arrows.push({id:a.id,x,y,vx:a.facing*520,vy:(a.targetY-y)/flight-240*flight,life:3,damage:m.damage});
        game.emit("arrow-shot");
      }
      if(a.time>=m.windup+m.active+m.recovery){z.attack=null;z.cooldown=.35;}
    }else{
      const dir=visible?Math.sign(dx):Math.sign(z.home-z.x);
      if(dir)z.facing=dir;
      const distance=Math.abs(dx),desired=z.type==="bow"?290:48;
      let move=visible&&distance>desired?dir:!visible&&Math.abs(z.home-z.x)>20?dir:0;
      if(visible&&z.type==="bow"&&distance<160)move=-dir;
      const probe=z.x+14+move*28,feet=z.y+z.h;
      if(move&&!solids.some(s=>probe>=s.x&&probe<=s.x+s.w&&Math.abs(surfaceHeight(s,probe)-feet)<22))move=0;
      const target=move*(z.type==="fist"?76:55);z.vx+=Math.max(-600*dt,Math.min(600*dt,target-z.vx));
      if(visible&&z.grounded&&z.cooldown<=0&&distance<(z.type==="bow"?610:88)){
        const move=z.type==="bow"?(distance<85?"shove":"shot"):z.type==="axe"?(z.serial%2?"sweep":"cleave"):(z.serial%2?"lunge":"jab");
        startZombieAttack(z,move,p);
      }
    }
    moveBody(z,dt,solids);
    if(z.y>2350){z.dead=true;z.ragdoll=[];z.deathTime=5;continue;}
    const strike=zombieStrike(z);
    if(!safe&&strike&&!z.attack.hit&&segmentBox(strike.x,strike.y,strike.ex,strike.ey,p,strike.pad)&&!wallBetween(strike.x,strike.y,p.x+13,p.y+24,solids)){
      z.attack.hit=true;receiveAttack(game,z.attack.id,MOVES[z.attack.move].damage,z.attack.facing);
      if(game.player!==p)return;
    }
  }
  let live=0;
  for(const arrow of game.arrows){
    const x=arrow.x,y=arrow.y;arrow.vy+=480*dt;arrow.x+=arrow.vx*dt;arrow.y+=arrow.vy*dt;arrow.life-=dt;
    if(arrow.life<=0)continue;
    const wall=terrainHit(x,y,arrow.x,arrow.y,solids),hit=segmentFraction(x,y,arrow.x,arrow.y,p,3);
    if(wall!==null&&(hit===null||wall<=hit))continue;
    if(hit!==null){
      if(!safe)receiveAttack(game,arrow.id,arrow.damage,Math.sign(arrow.vx));
      if(game.player!==p)return;continue;
    }
    game.arrows[live++]=arrow;
  }game.arrows.length=live;
}
