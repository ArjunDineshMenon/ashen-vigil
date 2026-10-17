import fs from "node:fs/promises";
import { createCanvas } from "@napi-rs/canvas";
import { createHarness, sceneGame } from "./render-region.mjs";
import { makeZombie, startZombieAttack, MOVES } from "../src/combat.js";
import { drawUndead } from "../src/undead.js";
import { updateCape } from "../src/cloth.js";
import { drawTraveler } from "../src/traveler.js";
import { surfaceHeight } from "../src/terrain.js";
const {renderer,canvas}=await createHarness();
const out="artifacts/combat-upgrade";await fs.mkdir(out,{recursive:true});
const g=sceneGame({x:6950,feet:640});
g.enemies=[makeZombie("study-fist","fist",7180,640),makeZombie("study-axe","axe",7420,640),makeZombie("study-bow","bow",7760,640)];
for(let i=0;i<60;i++)updateCape(g.player,1/120,g.time+i/120,g.solids());
g.camera={x:6600,y:145};renderer.draw(g);
await fs.writeFile(`${out}/encounter.jpg`,canvas.toBuffer("image/jpeg",94));
const sheet=createCanvas(1440,700),c=sheet.getContext("2d");c.fillStyle="#12191a";c.fillRect(0,0,1440,700);
for(let row=0;row<2;row++)for(let i=0;i<3;i++){
  const type=["fist","axe","bow"][i],z=makeZombie(type,type,0,62);z.y=0;z.facing=1;
  if(row){startZombieAttack(z,type==="fist"?"lunge":type==="axe"?"cleave":"shot",g.player);z.attack.time=MOVES[z.attack.move].windup*.88;}
  renderer.ctx=c;renderer.game={enemies:[z],arrows:[]};renderer.cam={x:-300};renderer.time=2;
  c.save();c.translate(i*480+240,row*350+275);c.scale(3.2,3.2);c.translate(-14,-62);drawUndead(renderer);c.restore();
  c.fillStyle="#d1b58b";c.textAlign="center";c.font="19px Georgia";c.fillText(`${["The Hollow","Grave Cleaver","Burial Hunter"][i]}${row?" · wind-up":""}`,i*480+240,row*350+320);
}
await fs.writeFile(`${out}/undead-study.png`,sheet.toBuffer("image/png"));
renderer.ctx=canvas.getContext("2d");
// A separate cloth pose study isolates actual simulation output.
const cloth=createCanvas(1200,380),cc=cloth.getContext("2d");cc.fillStyle="#12191a";cc.fillRect(0,0,1200,380);
const runner=sceneGame({x:800,feet:640});runner.enemies=[];
const support=runner.solids().find(s=>800>=s.x&&813<=s.x+s.w&&Math.abs(surfaceHeight(s,813)-640)<50);
runner.player.y=surfaceHeight(support,813)-runner.player.h;
for(let i=0;i<4;i++){
  for(let n=0;n<40;n++)runner.update(1/120,i<2?{right:true,sprint:true}:{left:true,sprint:true});
  renderer.ctx=cc;renderer.game=runner;renderer.time=runner.time;renderer.weight=1;
  cc.save();cc.translate(i*300+150,285);cc.scale(3,3);cc.translate(-runner.player.x-13,-runner.player.y-54);drawTraveler(renderer,runner.player);cc.restore();
  cc.fillStyle="#d1b58b";cc.textAlign="center";cc.font="18px Georgia";cc.fillText(i<2?"Sprint right":"Reverse left",i*300+150,340);
}
await fs.writeFile(`${out}/cape-study.png`,cloth.toBuffer("image/png"));
console.log(`Saved enemy, encounter and cloth views to ${out}`);
if(process.argv.includes("--motion")){
  // Real input drives this encounter; no animation or hit state is manually posed.
  const battle=sceneGame({x:14500,feet:1460});battle.state.equipped.armor=null;
  battle.enemies=[makeZombie("motion-fist","fist",14560,1460)];battle.enemies[0].cooldown=0;
  const frames=`${out}/motion`;await fs.mkdir(frames,{recursive:true});
  let dodged=false,perfect=0;const clip=createCanvas(800,400),ctx=clip.getContext("2d");
  for(let tick=0;tick<720;tick++){
    const z=battle.enemies[0],a=z.attack;
    const dodge=!dodged&&a&&a.time>=MOVES[a.move].windup-.04;
    if(dodge)dodged=true;
    const approach=tick>115&&Math.abs(battle.player.x-z.x)>40;
    battle.update(1/120,{dash:!!dodge,left:approach&&battle.player.x>z.x,right:approach&&battle.player.x<z.x,attack:tick>155&&tick%65===0});
    perfect+=battle.events.filter(e=>e.type==="perfect-dodge").length;battle.events=[];
    if(tick%5)continue;
    battle.camera={x:14150,y:1000};renderer.ctx=canvas.getContext("2d");renderer.draw(battle);
    ctx.drawImage(canvas,250*renderer.scale,300*renderer.scale,400*renderer.scale,200*renderer.scale,0,0,800,400);
    await fs.writeFile(`${frames}/${String(tick/5).padStart(3,"0")}.png`,clip.toBuffer("image/png"));
  }
  await fs.writeFile(`${out}/combat-aftermath.jpg`,clip.toBuffer("image/jpeg",93));
  console.log(`144 frames at 24 fps: ${perfect} perfect dodge, player health ${battle.state.health}, enemy health ${battle.enemies[0].health}`);
}
