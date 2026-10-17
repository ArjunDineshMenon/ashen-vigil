import test from "node:test";
import assert from "node:assert/strict";
import { Game } from "../src/engine.js";
import { makeZombie, receiveAttack, startZombieAttack, updateCombat, MOVES, PERFECT, segmentBox, sanctuary } from "../src/combat.js";
import { beginAction, dodgeProtected } from "../src/actions.js";
import { updateCape, capeAnchor } from "../src/cloth.js";
import { surfaceHeight } from "../src/terrain.js";
const step=(g,n,input={})=>{for(let i=0;i<n;i++)g.update(1/120,input);};
function arena(type="fist",distance=56){const g=new Game();g.player.x=14500;g.player.y=1406;g.enemies=[makeZombie("test",type,14500+distance,1460)];g.enemies[0].cooldown=0;g.state.inventory=["rusted-sword"];g.equip("rusted-sword");return g;}

test("first sword courtyard and resting flames remain safe from aggression",()=>{
  const g=new Game();assert.ok(sanctuary(g.player));
  g.player.x=13250;g.player.y=1406;assert.ok(sanctuary(g.player));
  g.enemies=[makeZombie("intruder","fist",13290,1460)];g.enemies[0].cooldown=0;
  step(g,240);assert.equal(g.state.health,100);assert.equal(g.enemies[0].attack,null);
});
test("a perfect dodge only protects the identified attack for 120 ms",()=>{
  const g=arena();beginAction(g,"dodge");g.player.action.time=.06;
  assert.equal(receiveAttack(g,"cut-a",20,1),"evaded");assert.equal(g.state.health,100);
  assert.equal(g.player.invulnerable,0);assert.ok(dodgeProtected(g.player,"cut-a"));
  assert.equal(dodgeProtected(g.player,"cut-b"),false);
  assert.equal(receiveAttack(g,"cut-a",20,1),"evaded");
  assert.equal(receiveAttack(g,"cut-b",20,1),"hit");assert.equal(g.state.health,80);
  assert.equal(g.events.filter(e=>e.type==="perfect-dodge").length,1);
});
test("early and late dodge contacts hurt; unrelated hazards are never perfect-dodge immune",()=>{
  for(const time of [.001,.116,.23]){const g=arena();beginAction(g,"dodge");g.player.action.time=time;receiveAttack(g,"a",15,1);assert.equal(g.state.health,85);}
  const g=arena();beginAction(g,"dodge");g.player.action.time=.05;receiveAttack(g,"a",20,1);g.damage(12);assert.equal(g.state.health,88);
});
test("weave expires without replenishing the same roll's one-use allowance",()=>{
  const g=arena();g.enemies=[];beginAction(g,"dodge");g.player.action.time=.03;receiveAttack(g,"a",10,1);
  step(g,16);assert.equal(g.player.weave,null);assert.equal(dodgeProtected(g.player,"a"),false);
  assert.equal(g.player.action.perfectUsed,true);
});
test("bare hands and cleavers telegraph before connecting and hit only once per attack",()=>{
  for(const type of ["fist","axe"]){const g=arena(type,42),z=g.enemies[0];startZombieAttack(z,type==="axe"?"sweep":"jab",g.player);
    step(g,25);assert.equal(g.state.health,100);
    step(g,75);assert.ok(g.state.health<100);const health=g.state.health;
    step(g,8);assert.equal(g.state.health,health);
  }
});
test("real attack collision triggers the narrow dodge and marks that swing consumed",()=>{
  const g=arena("fist",27),z=g.enemies[0];startZombieAttack(z,"jab",g.player);
  z.attack.time=MOVES.jab.windup+.02;beginAction(g,"dodge");g.player.action.time=.05;
  updateCombat(g,1/120,g.solids());assert.equal(g.state.health,100);assert.ok(g.player.weave);assert.equal(z.attack.hit,true);
});
test("a player input just before a jab earns a perfect dodge during normal simulation",()=>{
  const g=arena("fist",60);let dodged=false;
  for(let i=0;i<180;i++){
    const a=g.enemies[0].attack;
    const dash=!dodged&&a&&a.time>=MOVES[a.move].windup-.04;
    if(dash)dodged=true;
    g.update(1/120,{dash:!!dash});
  }
  assert.equal(g.state.health,100);assert.ok(g.player.x>14650);
  assert.equal(g.events.filter(e=>e.type==="perfect-dodge").length,1);
  assert.equal(g.player.weave,null);
});
test("a perfect weave consumes one arrow while a second simultaneous arrow still hits",()=>{
  const g=arena();g.enemies=[];beginAction(g,"dodge");g.player.action.time=.05;
  g.arrows=["first","second"].map(id=>({id,x:14470,y:1430,vx:12000,vy:0,damage:20,life:2}));
  updateCombat(g,1/120,g.solids());
  assert.equal(g.state.health,80);assert.equal(g.arrows.length,0);
  assert.equal(g.events.filter(e=>e.type==="perfect-dodge").length,1);
});
test("sword cuts damage a target once, then a second cut can stagger and kill",()=>{
  const g=arena("fist",35),z=g.enemies[0];z.cooldown=20;
  for(let i=0;i<3;i++){
    z.x=g.player.x+35;z.y=g.player.y;z.stun=0;
    beginAction(g,"swing");g.player.action.time=.23;
    updateCombat(g,1/120,g.solids());const health=z.health;
    updateCombat(g,1/120,g.solids());assert.equal(z.health,health);
  }
  assert.equal(z.health,0);assert.ok(z.dead);assert.ok(z.ragdoll.length===7);
});
test("sword cannot hit through a wall or behind the wielder",()=>{
  const g=arena("fist",40),z=g.enemies[0];beginAction(g,"swing");g.player.action.time=.23;
  updateCombat(g,1/120,[...g.solids(),{x:14528,y:1300,w:8,h:200}]);assert.equal(z.health,z.maxHealth);
  z.x=g.player.x-40;updateCombat(g,1/120,g.solids());assert.equal(z.health,z.maxHealth);
});
test("bow hunters release gravity-driven arrows that can hit the player",()=>{
  const g=arena("bow",280),z=g.enemies[0];startZombieAttack(z,"shot",g.player);
  step(g,90);assert.equal(g.arrows.length,0);
  step(g,45);assert.equal(g.arrows.length,1);const initial=g.arrows[0].vy;
  step(g,10);assert.ok(g.arrows[0].vy>initial);
  step(g,60);assert.ok(g.state.health<100);assert.equal(g.arrows.length,0);
});
test("swept arrows cannot tunnel through thin walls or players",()=>{
  assert.ok(segmentBox(0,10,100,10,{x:49,y:0,w:2,h:20}));
  const g=arena();g.enemies=[];g.arrows=[{id:"shot",x:14470,y:1430,vx:12000,vy:0,damage:20,life:2}];
  updateCombat(g,1/120,[...g.solids(),{x:14485,y:1300,w:3,h:200}]);assert.equal(g.state.health,100);assert.equal(g.arrows.length,0);
  g.arrows=[{id:"shot2",x:14470,y:1430,vx:12000,vy:0,damage:20,life:2}];updateCombat(g,1/120,g.solids());assert.equal(g.state.health,80);
});
test("close archers shove, and attacks do not turn mid-swing",()=>{
  const g=arena("bow",45),z=g.enemies[0];step(g,1);assert.equal(z.attack.move,"shove");const facing=z.attack.facing;
  g.player.x=z.x+70;step(g,20);assert.equal(z.attack.facing,facing);
});
test("pursuers stay on platforms instead of walking into bone pits",()=>{
  const g=arena();g.player.x=10400;g.player.y=1146;g.enemies=[makeZombie("edge","fist",10160,1185)];
  step(g,240);assert.ok(g.enemies[0].x+14<10200);assert.ok(g.enemies[0].grounded);
});
test("death ragdolls settle and respawn clears all transient combat state",()=>{
  const g=arena("fist",35),z=g.enemies[0];z.health=1;beginAction(g,"swing");g.player.action.time=.23;updateCombat(g,1/120,g.solids());
  step(g,420);assert.ok(z.ragdoll.every(n=>Number.isFinite(n.x)&&Number.isFinite(n.y)&&n.y<=1460));
  g.arrows.push({id:"old"});g.respawn();assert.equal(g.arrows.length,0);assert.equal(g.enemies.length,9);assert.equal(g.player.weave,null);
});
test("cape stays attached, trails a sprint, responds to reversal and respects terrain",()=>{
  const g=new Game();step(g,40);step(g,60,{right:true,sprint:true});
  const p=g.player,anchor=capeAnchor(p,g.time);assert.ok(Math.hypot(p.cape[0].x-anchor.x,p.cape[0].y-anchor.y)<.1);
  assert.ok(p.cape.at(-1).x<anchor.x);
  step(g,90,{left:true,sprint:true});const a=capeAnchor(p);assert.ok(p.cape.at(-1).x>a.x);
  assert.ok(p.cape.every(n=>Number.isFinite(n.x)&&Number.isFinite(n.y)));
  for(let i=1;i<p.cape.length;i++)assert.ok(Math.hypot(p.cape[i].x-p.cape[i-1].x,p.cape[i].y-p.cape[i-1].y)<7);
  const old=p.cape[0].x;p.x+=1000;updateCape(p,1/120,g.time,g.solids());assert.ok(p.cape[0].x>old+900);
});
test("cloth remains pinned and bounded through rolls, weaving, resting and ground contact",()=>{
  const g=arena();g.enemies=[];
  for(const kind of ["dodge","rest","swing"]){
    beginAction(g,kind);
    for(let i=0;i<40;i++){
      g.player.action.time=i/120;
      if(kind==="dodge"&&i===8)receiveAttack(g,"weave-cloth",10,1);
      if(g.player.weave){g.player.weave.remaining-=1/120;if(g.player.weave.remaining<=0)g.player.weave=null;}
      updateCape(g.player,1/120,i/120,g.solids());
      const a=capeAnchor(g.player,i/120);assert.equal(g.player.cape[0].x,a.x);assert.equal(g.player.cape[0].y,a.y);
      for(let j=1;j<9;j++)assert.ok(Math.hypot(g.player.cape[j].x-g.player.cape[j-1].x,g.player.cape[j].y-g.player.cape[j-1].y)<=5.201);
    }
  }
  // A forced embedded pose must not turn the cloth into a stretched vertical strip.
  g.player.y+=35;updateCape(g.player,1/120,1,g.solids());
  for(let j=1;j<9;j++)assert.ok(Math.hypot(g.player.cape[j].x-g.player.cape[j-1].x,g.player.cape[j].y-g.player.cape[j-1].y)<=5.201);
});
