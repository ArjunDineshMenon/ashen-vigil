// Development-only production Canvas renders, independent of any browser/save.
import fs from "node:fs/promises";
import { createCanvas } from "@napi-rs/canvas";
import { createHarness, sceneGame } from "./render-region.mjs";
import { objects } from "../src/world.js";
import { drawTraveler } from "../src/traveler.js";
const { renderer, canvas } = await createHarness();
const out = "artifacts/character-upgrade";
await fs.mkdir(out, { recursive: true });
const step = (g, n, input = {}) => { for (let i = 0; i < n; i++) g.update(1 / 120, input); };
const make = () => { const g = sceneGame({x:545,feet:640}); step(g, 2); return g; };
const poses = [];
let g = make(); poses.push(["Idle", structuredClone(g.player)]);
step(g, 28, {right:true}); poses.push(["Walk", structuredClone(g.player)]);
step(g, 23, {right:true,sprint:true}); poses.push(["Sprint", structuredClone(g.player)]);
g.update(1/120,{jump:true,right:true}); step(g, 12,{right:true}); poses.push(["Jump", structuredClone(g.player)]);
g.update(1/120,{jump:true}); step(g, 8); poses.push(["Double jump", structuredClone(g.player)]);
g=make();g.update(1/120,{dash:true});step(g,10);poses.push(["Dodge",structuredClone(g.player)]);
g=make();g.update(1/120,{attack:true});step(g,26);poses.push(["Sword cut",structuredClone(g.player)]);
g=make();g.interact(objects.find(o=>o.id==="spawn-flame"));step(g,50);poses.push(["Bow",structuredClone(g.player)]);
step(g,50);poses.push(["Kneel",structuredClone(g.player)]);
step(g,150);poses.push(["Rise",structuredClone(g.player)]);
renderer.draw(g);
const sheet = createCanvas(1500,660), c = sheet.getContext("2d");
c.fillStyle="#11191b";c.fillRect(0,0,1500,660);
for(let i=0;i<poses.length;i++) {
  const [label,p]=poses[i], x=(i%5)*300+150, y=Math.floor(i/5)*330+270;
  renderer.ctx=c;renderer.game=g;renderer.time=13.4;renderer.weight=1;
  c.save();c.translate(x,y);c.scale(3,3);c.translate(-p.x-p.w/2,-p.y-p.h);
  drawTraveler(renderer,p);c.restore();
  c.fillStyle="#d8bf93";c.font="18px Georgia";c.textAlign="center";c.fillText(label,x,y+37);
}
await fs.writeFile(`${out}/poses.png`,sheet.toBuffer("image/png"));
renderer.ctx=canvas.getContext("2d");
g=make();g.interact(objects.find(o=>o.id==="spawn-flame"));step(g,100);
g.camera={x:0,y:135};renderer.draw(g);
await fs.writeFile(`${out}/rest.jpg`,canvas.toBuffer("image/jpeg",94));
// Close-up uses the same world rendering, with a crop for inspecting joints/fire.
const detail=createCanvas(960,640),d=detail.getContext("2d");
d.drawImage(canvas,490,420,250,167,0,0,960,640);
await fs.writeFile(`${out}/rest-detail.png`,detail.toBuffer("image/png"));
console.log(`Saved ten poses and resting scene to ${out}`);
if (process.argv.includes("--motion")) {
  const frames = `${out}/frames`; await fs.mkdir(frames, {recursive:true});
  g=make();g.interact(objects.find(o=>o.id==="spawn-flame"));
  for(let i=0;i<72;i++) {
    g.camera={x:0,y:135};renderer.draw(g);
    d.drawImage(canvas,460,400,300,200,0,0,960,640);
    await fs.writeFile(`${frames}/${String(i).padStart(3,"0")}.png`,detail.toBuffer("image/png"));
    step(g,5);
  }
  console.log(`Saved 24 fps rest animation frames to ${frames}`);
}
