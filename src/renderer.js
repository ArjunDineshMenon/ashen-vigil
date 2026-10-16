import { WORLD, platforms, objects, ladders, gates } from './world.js';
const TAU=Math.PI*2;
const hash=n=>{const v=Math.sin(n*127.1+311.7)*43758.5453;return v-Math.floor(v);};
export class Renderer {
  constructor(canvas){this.canvas=canvas;this.ctx=canvas.getContext('2d',{alpha:false});this.width=1280;this.height=720;this.resize();window.addEventListener('resize',()=>this.resize());}
  resize(){const dpr=Math.min(window.devicePixelRatio||1,2);this.canvas.width=Math.round(innerWidth*dpr);this.canvas.height=Math.round(innerHeight*dpr);this.scale=this.canvas.width/1280;this.height=this.canvas.height/this.scale;}
  draw(game,{title=false}={}){
    const c=this.ctx;this.time=game.time;this.game=game;this.cam=game.camera;this.viewY=this.cam.y-(this.height-720)/2;
    c.setTransform(this.scale,0,0,this.scale,0,0);c.clearRect(0,0,1280,this.height);
    const underground=Math.max(0,Math.min(1,(this.cam.y-300)/650));this.underground=underground;
    const sky=c.createLinearGradient(0,0,0,this.height);sky.addColorStop(0,'#090f1b');sky.addColorStop(.55,'#1b3038');sky.addColorStop(1,'#33423c');c.fillStyle=sky;c.fillRect(0,0,1280,this.height);
    this.sky();this.farScenery();
    if(underground>0){c.fillStyle=`rgba(4,10,15,${underground*.92})`;c.fillRect(0,0,1280,this.height);this.cryptBackground();}
    c.save();c.translate(-this.cam.x,-this.viewY);if(game.shake>0)c.translate(Math.sin(game.time*80)*game.shake,Math.cos(game.time*71)*game.shake*.5);
    this.midScenery();
    for(const p of platforms)if(this.visible(p.x,p.w))this.platform(p);
    this.drawLadders();
    for(const o of objects)if(this.visible(o.x,300))this.object(o);
    this.player(game.player);
    for(const a of game.particles){c.globalAlpha=Math.min(1,a.life*2);c.fillStyle=a.color;c.fillRect(a.x,a.y,2,2);}c.globalAlpha=1;
    c.restore();
    this.atmosphere();
    const vig=c.createRadialGradient(640,this.height*.48,170,640,this.height*.5,850);vig.addColorStop(0,'#02070b00');vig.addColorStop(.7,'#02070b33');vig.addColorStop(1,'#02070bd9');c.fillStyle=vig;c.fillRect(0,0,1280,this.height);
    const top=c.createLinearGradient(0,0,0,170);top.addColorStop(0,'#02080dbb');top.addColorStop(1,'#02080d00');c.fillStyle=top;c.fillRect(0,0,1280,170);
    if(title){c.fillStyle='#050b121f';c.fillRect(0,0,1280,this.height);}
  }
  visible(x,w=0){return x+w>this.cam.x-300&&x<this.cam.x+1600;}
  sky(){const c=this.ctx;c.save();c.globalAlpha=1-this.underground;const mx=945-this.cam.x*.035,my=135-this.cam.y*.05;const g=c.createRadialGradient(mx,my,0,mx,my,210);g.addColorStop(0,'#b8c9b220');g.addColorStop(.3,'#b9cbbb0c');g.addColorStop(1,'#b9cbbb00');c.fillStyle=g;c.fillRect(mx-250,my-250,500,500);c.fillStyle='#b1c1b4';c.beginPath();c.arc(mx,my,39,0,TAU);c.fill();c.fillStyle='#93a99d';for(let i=0;i<12;i++){c.beginPath();c.arc(mx+(hash(i)-.5)*55,my+(hash(i+30)-.5)*55,hash(i+20)*9,0,TAU);c.fill();}for(let i=0;i<75;i++){c.fillStyle=`rgba(185,207,199,${hash(i+20)*.4})`;c.fillRect(hash(i)*1280,hash(i+22)*350,1,1);}c.restore();}
  farScenery(){const c=this.ctx;const xoff=this.cam.x*.16;const base=565-this.cam.y*.18;
    c.save();c.globalAlpha=1-this.underground*.8;
    for(let layer=0;layer<3;layer++){c.fillStyle=['#182832','#12212b','#102029'][layer];c.beginPath();c.moveTo(0,base+300);for(let i=-1;i<20;i++){const x=i*130-(xoff*(.25+layer*.32)%130);const y=base-80+layer*35-hash(i+layer*37)*90;c.lineTo(x,y);c.lineTo(x+65,y-40);}c.lineTo(1400,base+400);c.fill();}
    for(let i=-1;i<9;i++){const x=i*300-(xoff%300);const h=110+hash(i+42)*120;this.cathedral(x,base+15,h,hash(i+4));}
    for(let i=-1;i<14;i++){const x=i*140-((this.cam.x*.3)%140);this.tree(x,base+95,170+hash(i+24)*160,'#0c1b24',i);}
    // Pale mist separates the layers instead of flattening the silhouettes.
    const fog=c.createLinearGradient(0,base-70,0,base+170);fog.addColorStop(0,'#64817600');fog.addColorStop(.65,'#8ba29219');fog.addColorStop(1,'#90a89a00');c.fillStyle=fog;c.fillRect(0,base-70,1280,240);c.restore();
  }
  cathedral(x,base,h,seed){const c=this.ctx;c.fillStyle='#14232c';c.fillRect(x,base-h,150,h+100);c.beginPath();c.moveTo(x-8,base-h);c.lineTo(x+75,base-h-65);c.lineTo(x+160,base-h);c.fill();for(const dx of [12,112]){c.fillRect(x+dx,base-h-55,26,h+130);c.beginPath();c.moveTo(x+dx-4,base-h-55);c.lineTo(x+dx+13,base-h-135-seed*40);c.lineTo(x+dx+30,base-h-55);c.fill();}c.fillStyle='#29403f';for(let j=0;j<4;j++)this.archWindow(x+25+j*28,base-h+18,12,52);}
  archWindow(x,y,w,h){const c=this.ctx;c.beginPath();c.moveTo(x,y+h);c.lineTo(x,y+w);c.quadraticCurveTo(x,y,x+w/2,y-8);c.quadraticCurveTo(x+w,y,x+w,y+w);c.lineTo(x+w,y+h);c.closePath();c.fill();}
  tree(x,y,h,color,seed){const c=this.ctx;c.save();c.translate(x,y);c.strokeStyle=color;c.lineCap='round';const branch=(xx,yy,len,angle,depth)=>{if(depth===0)return;const ex=xx+Math.cos(angle)*len,ey=yy+Math.sin(angle)*len;c.lineWidth=depth*1.8;c.beginPath();c.moveTo(xx,yy);c.lineTo(ex,ey);c.stroke();branch(ex,ey,len*.65,angle-.45-hash(seed+depth)*.25,depth-1);branch(ex,ey,len*.58,angle+.5,depth-1);};branch(0,0,h*.38,-Math.PI/2,5);c.restore();}
  midScenery(){const c=this.ctx;
    const start=Math.floor((this.cam.x-250)/110);for(let i=start;i<start+17;i++){const x=i*110+hash(i)*50;const floor=platforms.filter(p=>!p.oneWay&&x>=p.x+20&&x<p.x+p.w-20&&p.y<1000).sort((a,b)=>a.y-b.y)[0];if(!floor||x>8050)continue;this.grave(x,floor.y,22+hash(i+9)*38,hash(i+4));}
    for(let i=Math.floor(this.cam.x/650)-1;i<Math.floor(this.cam.x/650)+4;i++){const x=i*650+80;if(x>8200)continue;this.tree(x,655,260+hash(i+200)*100,'#0a171c',i+100);}
    // Twisted wrought iron perimeter.
    for(const p of platforms){if(p.oneWay||p.y>900||!this.visible(p.x,p.w))continue;c.strokeStyle='#182a2d';c.lineWidth=2;for(let x=Math.max(p.x,Math.floor(this.cam.x/28)*28);x<Math.min(p.x+p.w,this.cam.x+1400)&&x<8200;x+=28){c.beginPath();c.moveTo(x,p.y);c.lineTo(x,p.y-75);c.lineTo(x-4,p.y-67);c.moveTo(x,p.y-75);c.lineTo(x+4,p.y-67);c.stroke();}c.strokeStyle='#263536';c.beginPath();c.moveTo(p.x,p.y-37);c.lineTo(p.x+p.w,p.y-37);c.stroke();}
  }
  grave(x,y,h,seed){const c=this.ctx;c.save();c.translate(x,y);c.rotate((seed-.5)*.25);c.fillStyle='#253735';c.strokeStyle='#52615955';c.lineWidth=1;if(seed>.7){c.fillRect(-5,-h,10,h);c.fillRect(-18,-h+12,36,7);}else{c.beginPath();c.moveTo(-16,0);c.lineTo(-16,-h+13);c.quadraticCurveTo(-16,-h-2,0,-h-4);c.quadraticCurveTo(16,-h-2,16,-h+13);c.lineTo(16,0);c.closePath();c.fill();c.stroke();c.fillStyle='#142425';c.fillRect(-1,-h+9,2,15);c.fillRect(-6,-h+14,12,2);}c.restore();}
  platform(p){const c=this.ctx;const earth=p.kind==='earth';const g=c.createLinearGradient(0,p.y,0,p.y+200);g.addColorStop(0,earth?'#273937':'#303e3d');g.addColorStop(.15,earth?'#172625':'#202d2d');g.addColorStop(1,'#0a141a');c.fillStyle=g;c.fillRect(p.x,p.y,p.w,p.h);c.fillStyle=earth?'#6c7d62':'#718078';c.fillRect(p.x,p.y,p.w,3);c.fillStyle='#a7b38a33';c.fillRect(p.x,p.y,p.w,1);
    c.strokeStyle='#86918013';c.lineWidth=1;const rows=Math.min(10,Math.ceil(p.h/30));for(let row=0;row<rows;row++){const y=p.y+8+row*30;c.beginPath();c.moveTo(p.x,y);c.lineTo(p.x+p.w,y);c.stroke();for(let col=0;col<p.w/60;col++){const x=p.x+col*60+(row%2)*30;c.beginPath();c.moveTo(x,y);c.lineTo(x-3,y+30);c.stroke();}}
    for(let i=0;i<p.w/13;i++){const x=p.x+i*13;if(!this.visible(x,20))continue;const n=hash(x);c.strokeStyle=n>.5?'#64795b':'#445b46';c.lineWidth=1;c.beginPath();c.moveTo(x,p.y);c.lineTo(x-4,p.y-3-n*9);c.moveTo(x,p.y);c.lineTo(x+2,p.y-4-n*12);c.stroke();if(n>.85){c.strokeStyle='#304e43';c.beginPath();c.moveTo(x,p.y+3);c.quadraticCurveTo(x+5,p.y+25,x-3,p.y+50);c.stroke();}}
    c.fillStyle='#09141a';for(let i=0;i<p.w/80;i++){const x=p.x+i*80+hash(i)*30;c.beginPath();c.moveTo(x,p.y+p.h);c.lineTo(x+20,p.y+p.h-20-hash(x)*40);c.lineTo(x+45,p.y+p.h);c.fill();}
  }
  object(o){const c=this.ctx;const t=this.time;const open=this.game.state.opened.includes(o.id);c.save();c.translate(o.x,o.y);
    if(o.type==='coffin'){c.fillStyle='#364440';c.beginPath();c.moveTo(-70,0);c.lineTo(-78,-23);c.lineTo(-60,-38);c.lineTo(47,-38);c.lineTo(69,-23);c.lineTo(62,0);c.fill();c.fillStyle='#101e20';c.fillRect(-61,-30,108,18);c.strokeStyle='#728071';c.strokeRect(-64,-31,114,20);c.save();c.rotate(-.45);c.fillStyle='#43514a';c.fillRect(-104,-25,122,12);c.strokeStyle='#7c8774';c.strokeRect(-104,-25,122,12);c.restore();}
    if(o.type==='flame'){this.glow(0,-35,130,'#efa858',.18);c.fillStyle='#34413a';c.beginPath();c.moveTo(-35,0);c.lineTo(-24,-10);c.lineTo(28,-10);c.lineTo(39,0);c.fill();c.fillStyle='#77806a';for(let i=0;i<5;i++){c.save();c.translate((i-2)*10,-9);c.rotate((i-2)*.24);c.fillRect(-6,-3,14,8);c.restore();}c.strokeStyle='#a19165';c.lineWidth=4;c.beginPath();c.moveTo(2,-8);c.lineTo(8,-68);c.stroke();c.strokeStyle='#aea47d';c.lineWidth=2;c.beginPath();c.moveTo(-3,-46);c.lineTo(16,-43);c.stroke();for(let i=0;i<6;i++){const s=Math.sin(t*5+i*2);c.fillStyle=['#e88d3f','#e7b459','#f1d291'][i%3];c.globalAlpha=.6;c.beginPath();c.moveTo(-12+i*4,-10);c.quadraticCurveTo(-21+s*8,-30,2+s*11,-66-i*3);c.quadraticCurveTo(14+s*4,-28,13-i*3,-10);c.fill();}c.globalAlpha=1;for(let i=0;i<12;i++){const f=(t*.3+hash(i))%1;c.fillStyle=`rgba(246,193,104,${1-f})`;c.fillRect(Math.sin(i*23+t)*25*f,-20-f*110,1.5,2.5);}if(this.game.state.checkpoint===o.id){c.fillStyle='#d5b577';c.font='8px Inter,Arial';c.textAlign='center';c.fillText('SANCTUARY',0,-107);}}
    if(o.type==='arch')this.arch(0,0,o.w||180,o.h||280);
    if(o.type==='column'){const h=o.h||200;c.fillStyle='#36453f';c.fillRect(-31,-12,62,12);c.fillRect(-22,-h,44,h-10);c.fillStyle='#526157';c.fillRect(-15,-h,4,h-15);c.fillStyle='#1e302e';c.fillRect(11,-h,4,h-15);if(o.broken){c.fillStyle='#1a2b29';c.beginPath();c.moveTo(-22,-h);c.lineTo(-9,-h+14);c.lineTo(2,-h+3);c.lineTo(12,-h+20);c.lineTo(22,-h);c.fill();}else{c.fillStyle='#4c5c51';c.fillRect(-30,-h-12,60,17);}}
    if(o.type==='inscription'){c.fillStyle='#3f4e45';c.fillRect(-17,-52,34,52);c.fillStyle='#8c987477';c.fillRect(-12,-47,24,3);c.fillStyle='#172a2b';for(let i=0;i<4;i++)c.fillRect(-9,-38+i*6,18-i*2,1);}
    if(o.type==='chest'){if(!open)this.glow(0,-18,75,'#d7bd6e',.1);c.fillStyle=open?'#343b2e':'#5a4f38';c.fillRect(-24,-24,48,24);c.strokeStyle='#b09b63';c.lineWidth=2;c.strokeRect(-24,-24,48,24);c.fillStyle='#2a302a';c.fillRect(-18,-21,36,17);c.fillStyle='#9b8755';c.fillRect(-16,-24,4,24);c.fillRect(13,-24,4,24);c.fillRect(-4,-16,8,8);c.save();c.translate(-24,-24);c.rotate(open?-.85:0);c.fillStyle='#675a3e';c.fillRect(0,-11,48,12);c.strokeStyle='#b4a06b';c.strokeRect(0,-11,48,12);c.restore();if(!open){c.fillStyle='#edd899';c.fillRect(-1,-13,2,3);}}
    if(o.type==='corpse'){c.fillStyle='#3b4b45';c.beginPath();c.ellipse(0,-10,32,9,-.1,0,TAU);c.fill();c.fillStyle='#56655b';c.beginPath();c.arc(-29,-12,10,0,TAU);c.fill();c.strokeStyle='#5d6c60';c.lineWidth=6;c.beginPath();c.moveTo(16,-10);c.lineTo(44,-5);c.moveTo(10,-14);c.lineTo(37,-23);c.stroke();c.strokeStyle='#817b5e';c.lineWidth=2;c.beginPath();c.moveTo(-5,-20);c.lineTo(16,-4);c.stroke();const fright=Math.max(0,1-Math.abs(this.game.player.x-o.x)/330);for(let i=0;i<3;i++){const f=fright*150;const x=15+i*18+Math.sin(t+i)*f*.7;const y=-25-i*11-f;c.strokeStyle='#0a141b';c.lineWidth=3;c.beginPath();c.moveTo(x-9,y-Math.sin(t*9+i)*7);c.lineTo(x,y);c.lineTo(x+10,y-Math.sin(t*9+i)*7);c.stroke();}}
    if(o.type==='standard'){c.strokeStyle='#596459';c.lineWidth=4;c.beginPath();c.moveTo(0,0);c.lineTo(0,-150);c.stroke();c.fillStyle='#484138';c.beginPath();c.moveTo(1,-145);c.lineTo(55,-142+Math.sin(t*2)*4);c.lineTo(50,-72);c.lineTo(38,-80);c.lineTo(25,-68);c.lineTo(5,-75);c.fill();c.strokeStyle='#a08b5a77';c.lineWidth=2;c.beginPath();c.moveTo(18,-125);c.lineTo(38,-98);c.moveTo(38,-125);c.lineTo(18,-98);c.stroke();}
    if(o.type==='statue'){const h=o.h||220;c.fillStyle='#374842';c.fillRect(-36,-15,72,15);c.fillRect(-28,-30,56,16);c.beginPath();c.moveTo(-24,-31);c.lineTo(-20,-h+40);c.quadraticCurveTo(0,-h+17,20,-h+40);c.lineTo(28,-31);c.lineTo(12,-37);c.lineTo(0,-30);c.lineTo(-13,-39);c.fill();c.fillStyle='#46564c';c.beginPath();c.arc(0,-h+22,17,0,TAU);c.fill();c.fillStyle='#192b2a';c.beginPath();c.moveTo(-5,-h+15);c.lineTo(11,-h+17);c.lineTo(7,-h+33);c.lineTo(-5,-h+29);c.fill();c.strokeStyle='#70816b';c.lineWidth=3;c.beginPath();c.moveTo(-8,-h+54);c.lineTo(-9,-45);c.moveTo(15,-h+55);c.lineTo(10,-38);c.stroke();c.strokeStyle='#213a30';c.lineWidth=5;c.beginPath();c.moveTo(-24,-80);c.lineTo(-13,-67);c.lineTo(-23,-52);c.stroke();}
    c.restore();
  }
  arch(x,y,w,h){const c=this.ctx;c.fillStyle='#2d3c39';c.fillRect(x-w/2-22,y-h+70,37,h-70);c.fillRect(x+w/2-15,y-h+70,37,h-70);c.strokeStyle='#41514a';c.lineWidth=36;c.beginPath();c.moveTo(x-w/2-3,y-h+90);c.quadraticCurveTo(x-w/2,y-h+12,x,y-h);c.quadraticCurveTo(x+w/2,y-h+12,x+w/2+3,y-h+90);c.stroke();c.lineWidth=1;c.strokeStyle='#86907944';for(let i=0;i<6;i++){const y1=y-i*38;c.beginPath();c.moveTo(x-w/2-23,y1);c.lineTo(x-w/2+15,y1);c.moveTo(x+w/2-15,y1);c.lineTo(x+w/2+23,y1);c.stroke();}c.fillStyle='#42543f';c.fillRect(x-w/2-30,y-12,53,12);c.fillRect(x+w/2-23,y-12,53,12);c.strokeStyle='#40593f';c.lineWidth=3;c.beginPath();c.moveTo(x+w/2+16,y-h+70);c.bezierCurveTo(x+w/2-5,y-h+140,x+w/2+38,y-180,x+w/2+5,y-70);c.stroke();}
  glow(x,y,r,color,alpha){const c=this.ctx;const g=c.createRadialGradient(x,y,0,x,y,r);g.addColorStop(0,color+Math.floor(alpha*255).toString(16).padStart(2,'0'));g.addColorStop(.45,color+'10');g.addColorStop(1,color+'00');c.fillStyle=g;c.fillRect(x-r,y-r,r*2,r*2);}
  player(p){const c=this.ctx;const walking=Math.abs(p.vx)>20&&p.grounded;const stride=walking?Math.sin(this.time*14)*8:Math.sin(this.time*2)*1;const airborne=!p.grounded&&!p.climbing;c.save();c.translate(p.x+p.w/2,p.y+p.h);if(p.invulnerable>0&&Math.floor(this.time*20)%2)c.globalAlpha=.4;
    this.glow(0,-30,70,'#b4cec6',.07);
    if(p.dash>0){for(let i=1;i<5;i++){c.fillStyle=`rgba(167,202,189,${.12-i*.02})`;c.fillRect(-10-p.facing*i*15,-45,20,40);}}
    c.scale(p.facing,1);c.fillStyle='#0a1116';c.beginPath();c.ellipse(0,-1,23,4,0,0,TAU);c.fill();
    // Long tattered cloak, scarf and visible armored silhouette.
    c.fillStyle='#334441';c.beginPath();c.moveTo(-10,-42);c.lineTo(8,-40);c.lineTo(11,-13);c.lineTo(4,-18);c.lineTo(-2,-11);c.lineTo(-8,-17);c.lineTo(-18-Math.abs(p.vx)*.025,-14+Math.sin(this.time*7)*3);c.closePath();c.fill();c.strokeStyle='#7c8c79';c.lineWidth=1;c.beginPath();c.moveTo(-8,-37);c.lineTo(-12,-18);c.stroke();
    c.strokeStyle='#1b282b';c.lineWidth=7;c.lineCap='round';c.beginPath();c.moveTo(-4,-21);c.lineTo(-5-stride,-9);c.lineTo(-5-stride+(airborne?-6:0),-2-(airborne?6:0));c.moveTo(4,-20);c.lineTo(5+stride,-10);c.lineTo(6+stride+(airborne?6:0),-2);c.stroke();c.strokeStyle='#778374';c.lineWidth=2;c.beginPath();c.moveTo(-5-stride,-9);c.lineTo(-5-stride,-3);c.moveTo(6+stride,-9);c.lineTo(6+stride,-3);c.stroke();
    c.fillStyle='#475a54';c.beginPath();c.moveTo(-10,-39);c.lineTo(6,-43);c.lineTo(12,-29);c.lineTo(5,-20);c.lineTo(-7,-23);c.fill();c.fillStyle='#a19775';c.fillRect(-8,-27,17,3);c.fillStyle='#68786b';c.fillRect(8,-38,8,7);
    c.strokeStyle='#54685f';c.lineWidth=5;c.beginPath();c.moveTo(11,-34);c.lineTo(15,-24+stride*.1);c.stroke();c.fillStyle='#a29470';c.fillRect(12,-24,5,5);
    c.fillStyle='#6c7f73';c.beginPath();c.moveTo(-11,-42);c.quadraticCurveTo(-13,-59,0,-59);c.quadraticCurveTo(13,-58,12,-44);c.lineTo(4,-38);c.closePath();c.fill();c.fillStyle='#101b20';c.beginPath();c.moveTo(0,-54);c.lineTo(11,-51);c.lineTo(10,-42);c.lineTo(1,-42);c.closePath();c.fill();c.fillStyle='#b7cbbb';c.fillRect(5,-49,5,1);
    c.fillStyle='#a19a72';c.beginPath();c.moveTo(-8,-42);c.lineTo(6,-40);c.lineTo(7,-36);c.lineTo(-10,-37);c.fill();c.fillStyle='#666e52';c.beginPath();c.moveTo(-8,-40);c.lineTo(-23-Math.abs(p.vx)*.018,-38+Math.sin(this.time*8)*3);c.lineTo(-15,-34);c.lineTo(-6,-36);c.fill();
    if(this.game.state.equipped.sword){c.strokeStyle='#9aab9f';c.lineWidth=3;c.beginPath();c.moveTo(14,-19);c.lineTo(28,-3);c.stroke();c.strokeStyle='#aa935f';c.lineWidth=2;c.beginPath();c.moveTo(11,-14);c.lineTo(19,-21);c.stroke();}c.restore();
  }
  drawLadders(){}
  cryptBackground(){}
  atmosphere(){const c=this.ctx;const t=this.time;for(let i=0;i<55;i++){const x=(hash(i)*1500-t*(8+hash(i+1)*12)-this.cam.x*.2)%1500;const y=(hash(i+9)*this.height+t*(1+hash(i)*3))%this.height;c.globalAlpha=.12+hash(i+18)*.2;c.fillStyle=i%7===0?'#c2b689':'#a5bcb2';c.fillRect(x<0?x+1500:x,y,hash(i)*2+1,1);}c.globalAlpha=1;
    for(let i=0;i<4;i++){const y=this.height*.62+i*40+Math.sin(t*.15+i)*20;const g=c.createLinearGradient(0,y-35,0,y+35);g.addColorStop(0,'#93ada000');g.addColorStop(.5,'#93ada008');g.addColorStop(1,'#93ada000');c.fillStyle=g;c.fillRect(0,y-35,1280,70);}
  }
}
