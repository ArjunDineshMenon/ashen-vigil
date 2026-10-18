// Export engine-neutral map data. Coordinates remain pixels, with +Y downward.
import fs from 'node:fs/promises';
import { WORLD, regions, platforms, objects, ladders, gates, items } from '../src/world.js';
import { ENCOUNTERS, MOVES } from '../src/combat.js';
const root = new URL('../unity/AshenVigil/Assets/Resources/', import.meta.url);
const tuning=JSON.parse(await fs.readFile(new URL('../unity/combat-tuning.json',import.meta.url)));
await fs.mkdir(new URL('World/', root), {recursive:true});
const terrain = p => ({...p, surface:(p.surface||[]).map(([x,y])=>({x,y}))});
const data = {...WORLD, regions:regions.map(r=>({...r,maxY:r.maxY??100000})),
  platforms:platforms.map(terrain), objects, ladders, gates:gates.map(terrain),
  items:Object.entries(items).map(([id,item])=>({id,...item})),
  encounters:[...ENCOUNTERS,...tuning.extraEncounters].map(([id,type,x,floor])=>({id,type,x,floor})),
  moves:Object.entries({...MOVES,...tuning.moves}).map(([id,move])=>({id,...move}))};
await fs.writeFile(new URL('World/graveyard.json',root),JSON.stringify(data,null,2)+'\n');
const opening=JSON.parse(await fs.readFile(new URL('../assets/graveyard/sprites.json',import.meta.url)));
const depths=JSON.parse(await fs.readFile(new URL('../assets/graveyard/depths-sprites.json',import.meta.url)));
const undead=JSON.parse(await fs.readFile(new URL('../assets/graveyard/undead-sprites.json',import.meta.url)));
const sprites=[...Object.entries(opening).map(([id,rect])=>({id,sheet:'atlas',rect})),
  ...Object.entries({...depths,...undead}).map(([id,v])=>({id,...v}))];
await fs.writeFile(new URL('World/sprites.json',root),JSON.stringify({sprites},null,2)+'\n');
console.log(`Exported ${data.platforms.length} platforms, ${objects.length} props, ${regions.length} areas and ${data.encounters.length} encounters.`);
