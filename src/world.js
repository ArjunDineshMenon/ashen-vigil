export const WORLD = { width: 6000, height: 2250, spawn: {x: 300, y: 585}, version: 1 };
export const regions = [
  { id: 'tomb', name: 'The Unmarked Tomb', numeral: '01', x: 0, end: 1500, tone: 'graveyard', description: 'Where the forgotten awaken.' },
  { id: 'watchman', name: 'The Fallen Watchman', numeral: '02', x: 1500, end: 2750, tone: 'graveyard', description: 'A final watch. A blade left behind.' },
  { id: 'procession', name: 'The Broken Procession', numeral: '03', x: 2750, end: 6000, tone: 'graveyard', description: 'An old road, sundered by the roots.' }
];
export const platforms = [
  { id: 'spawn-ground', x: -200, y: 640, w: 1750, h: 1600, kind: 'earth' },
  { id: 'watchman-ground', x: 1550, y: 640, w: 1200, h: 1600, kind: 'earth' },
  { id: 'procession-start', x: 2750, y: 640, w: 280, h: 210, kind: 'stone' },
  { id: 'procession-1', x: 3140, y: 620, w: 230, h: 230, kind: 'stone' },
  { id: 'procession-2', x: 3500, y: 570, w: 220, h: 280, kind: 'stone' },
  { id: 'procession-3', x: 3880, y: 510, w: 250, h: 340, kind: 'stone' },
  { id: 'procession-4', x: 4320, y: 560, w: 250, h: 290, kind: 'stone' },
  { id: 'procession-5', x: 4770, y: 480, w: 260, h: 370, kind: 'stone' },
  { id: 'procession-6', x: 5250, y: 550, w: 240, h: 300, kind: 'stone' },
  { id: 'procession-end', x: 5700, y: 640, w: 300, h: 1610, kind: 'earth' },
  { id: 'recovery-path', x: 2850, y: 850, w: 2850, h: 1400, kind: 'earth' },
  { id: 'recovery-step-1', x: 5550, y: 750, w: 95, h: 18, kind: 'stone', oneWay: true },
  { id: 'upper-route-1', x: 3320, y: 430, w: 130, h: 22, kind: 'stone', oneWay: true },
  { id: 'upper-route-2', x: 3610, y: 295, w: 140, h: 22, kind: 'stone', oneWay: true },
  { id: 'upper-route-cache', x: 3930, y: 180, w: 440, h: 32, kind: 'stone', oneWay: true }
];
export const objects = [
  { id: 'coffin', type: 'coffin', x: 210, y: 640 },
  { id: 'spawn-flame', type: 'flame', x: 590, y: 640, name: 'The Unmarked Tomb' },
  { id: 'spawn-inscription', type: 'inscription', x: 880, y: 640, title: 'A name erased', text: 'No name. No epitaph. Only the warmth of a dying flame.\n\nWalk east, wanderer. The dead have kept the road for you.' },
  { id: 'spawn-arch', type: 'arch', x: 1300, y: 640, w: 180, h: 300 },
  { id: 'watchman-statue', type: 'statue', x: 1800, y: 640, h: 190 },
  { id: 'watchman-corpse', type: 'corpse', x: 2130, y: 640 },
  { id: 'watchman-chest', type: 'chest', x: 2235, y: 640, item: 'rusted-sword' },
  { id: 'watchman-inscription', type: 'inscription', x: 2450, y: 640, title: 'The last watch', text: 'He waited for a dawn that never came.\n\nTake his blade. The earth has no further use for steel.' },
  { id: 'watchman-standard', type: 'standard', x: 2580, y: 640 },
  { id: 'procession-sign', type: 'inscription', x: 2880, y: 640, title: 'The broken road', text: 'The procession ended here. Their footsteps did not.\n\nHold Space for a higher jump. Press it again in the air to rise once more. Hold Shift to run. L carries you across a gap.\n\nShould you fall, the lower path will carry you onward. Look up: the patient keep their treasures above.' },
  { id: 'procession-healing', type: 'chest', x: 3240, y: 620, item: 'healing-draught' },
  { id: 'pilgrim-sword-chest', type: 'chest', x: 4260, y: 180, item: 'pilgrim-sword' },
  { id: 'upper-statue', type: 'statue', x: 4030, y: 180, h: 150 },
  { id: 'broken-column-1', type: 'column', x: 4030, y: 510, h: 90, broken: true },
  { id: 'broken-column-2', type: 'column', x: 4890, y: 480, h: 125, broken: true },
  { id: 'wayside-flame', type: 'flame', x: 5390, y: 850, name: 'The Lower Procession' },
  { id: 'procession-arch', type: 'arch', x: 5870, y: 640, w: 150, h: 240 }
];
export const items = {
  'rusted-sword': { name: 'Rusted Sword', type: 'sword', slot: 'sword', description: 'The watchman’s worn blade. Its edge is lost, but its purpose remains. A beginning, however humble.' },
  'healing-draught': { name: 'Healing Draught', type: 'supply', description: 'A small warmth against the cold. Restores 45 health. Press Q to drink.' },
  'pilgrim-sword': { name: 'Pilgrim’s Longsword', type: 'sword', slot: 'sword', description: 'A well-kept blade concealed above the broken road. Stronger steel for a darker journey. Select it in your inventory and press Enter to equip.' }
};
export const ladders = [];
export const gates = [];
export function regionAt(x, y) { return regions.find(r => x >= r.x && x < r.end) || regions.at(-1); }
export function objectiveFor(state) {
  if(state.inventory.includes('rusted-sword'))return ['Follow the broken procession.', 'Beyond the courtyard, the old road falls away.'];
  if(state.visited.includes('watchman'))return ['Search beside the fallen watchman.', 'A chest glimmers at the end of his watch.'];
  return state.checkpoint === 'spawn-flame' ? ['Follow the ruined arch.', 'The graveyard stretches east.'] : ['Kindle the resting flame.', 'A sanctuary for those who have no grave.'];
}
