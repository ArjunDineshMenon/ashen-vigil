import { MOVES, zombieStrike } from "./combat.js";
import { twoBone } from "./motion.js";

export function drawUndead(r) {
  const c=r.ctx,a=r.assets;if(!a?.ready)return;
  function segment(from,to,width,half=0,id="undead-arm"){
    const rect=a.rects[id];c.save();c.translate(from.x,from.y);c.rotate(Math.atan2(to.y-from.y,to.x-from.x)-Math.PI/2);
    c.drawImage(a.images.undead,rect[0],rect[1]+(half===null?0:rect[3]*half/2),rect[2],rect[3]/(half===null?1:2),-width/2,-1,width,Math.hypot(to.x-from.x,to.y-from.y)+2);c.restore();
  }
  for(const z of r.game.enemies||[]){
    if(!r.visible(z.x-120,240))continue;
    if(z.dead){
      if(!z.ragdoll?.length)continue;const n=z.ragdoll;
      c.save();c.globalAlpha=.7;
      for(const [i,j] of [[1,3],[1,4],[2,5],[2,6]])segment(n[i],n[j],i===2?10:8,null,i===2?"undead-leg":"undead-arm");
      c.save();c.translate(n[2].x,n[2].y);c.rotate(Math.atan2(n[1].y-n[2].y,n[1].x-n[2].x)+Math.PI/2);
      a.sprite(c,`${z.type}-torso`,-14,-23,28,31);c.restore();
      c.save();c.translate(n[0].x,n[0].y);c.rotate(Math.atan2(n[0].y-n[1].y,n[0].x-n[1].x)+Math.PI/2);c.scale(z.facing,1);
      a.sprite(c,`${z.type}-head`,-9,-12,19,23);c.restore();c.restore();continue;
    }
    const phase=(z.motion?.phase||0)*Math.PI*2,attack=z.attack,m=attack&&MOVES[attack.move];
    const wind=attack?Math.min(1,attack.time/m.windup):0;
    const feet=z.y+z.h,center=z.x+14;
    r.shadow(center,feet,19,.5);
    c.save();c.translate(center,feet);c.scale(z.facing,1);
    const hip={x:-3,y:-29+Math.sin(phase*2)*1.2};
    for(let i=0;i<2;i++){
      const f=z.motion?.feet[i],foot=f?{x:(f.x-center)*z.facing,y:f.y-feet}:{x:i?8:-8,y:0};
      const knee=twoBone(hip,foot,17,18,-1);c.globalAlpha=i?1:.66;
      segment(hip,knee,10,0,"undead-leg");segment(knee,foot,9,1,"undead-leg");
    }c.globalAlpha=1;
    const lean=.2+Math.sin(r.time*1.7+z.home)*.035+(z.stun>0?-.35:0);
    c.save();c.translate(hip.x,hip.y);c.rotate(lean);
    a.sprite(c,`${z.type}-torso`,-14,-24,29,35);
    c.save();c.translate(4,-27);c.rotate(Math.sin(r.time*2.3+z.home)*.045-(attack?.move==="shot"?.08:0));
    a.sprite(c,`${z.type}-head`,-9,-15,21,26);c.restore();c.restore();
    const shoulder={x:7,y:-45};let hand={x:21+Math.sin(phase)*4,y:-25};
    const strike=zombieStrike(z);
    if(z.type==="bow")hand={x:29,y:-40};
    if(attack&&attack.move!=="shot"){
      if(strike)hand=z.type==="axe"?{x:Math.min(31,(strike.ex-center)*z.facing*.6),y:Math.max(-65,Math.min(-18,strike.ey-feet))}:{x:(strike.ex-center)*z.facing,y:strike.ey-feet};
      else if(attack.time<m.windup)hand={x:z.type==="axe"?-5-wind*6:13-wind*15,y:z.type==="axe"?-45-wind*20:-31};
    }
    const elbow=twoBone(shoulder,hand,14,16,1);
    // Far arm stays asymmetric and reaches forward as the corpse stalks.
    c.globalAlpha=.65;const backHand={x:z.type==="bow"?18-wind*11:16,y:-30};
    segment({x:-6,y:-43},{x:0,y:-31},8);segment({x:0,y:-31},backHand,7,1);c.globalAlpha=1;
    segment(shoulder,elbow,9);segment(elbow,hand,8,1);
    if(z.type==="axe"){
      c.save();c.translate(hand.x,hand.y);const angle=strike?Math.atan2(strike.ey-strike.y,(strike.ex-strike.x)*z.facing):attack?-1.8-wind*.4:.6;
      c.rotate(angle+Math.PI/2);a.sprite(c,"cleaver",-7,-35,14,42);c.restore();
    }
    if(z.type==="bow"){
      a.sprite(c,"bow",26,-65,13,49);
      if(attack?.move==="shot"&&attack.time<m.windup){
        c.strokeStyle="#9f967c";c.lineWidth=.6;c.beginPath();c.moveTo(29,-63);c.lineTo(26-wind*13,-40);c.lineTo(29,-18);c.stroke();
        a.sprite(c,"arrow",8-wind*8,-42,36,5);
      }
    }
    if(z.hitFlash>0){c.globalCompositeOperation="screen";c.globalAlpha=z.hitFlash*2.5;a.sprite(c,`${z.type}-torso`,-14,-53,29,35);c.globalCompositeOperation="source-over";c.globalAlpha=1;}
    // A subtle amber tell on the weapon/hand accompanies the physical wind-up.
    if(attack&&attack.time<m.windup&&attack.time>m.windup-.22){c.fillStyle="#e0bb80";c.beginPath();c.arc(hand.x,hand.y,1.6,0,Math.PI*2);c.fill();}
    c.restore();
    if(z.health<z.maxHealth || attack){c.fillStyle="#15120fe6";c.fillRect(center-21,z.y-15,42,3);c.fillStyle="#9b624d";c.fillRect(center-21,z.y-15,42*z.health/z.maxHealth,3);}
  }
  for(const arrow of r.game.arrows||[]){if(!r.visible(arrow.x-30,60))continue;c.save();c.translate(arrow.x,arrow.y);c.rotate(Math.atan2(arrow.vy,arrow.vx));a.sprite(c,"arrow",-25,-2,29,4);c.restore();}
}
