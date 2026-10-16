export const WORLD = { width: 2750, height: 2050, spawn: {x: 300, y: 585}, version: 1 };
export const regions = [
  { id: 'tomb', name: 'The Unmarked Tomb', numeral: '01', x: 0, end: 1500, tone: 'graveyard', description: 'Where the forgotten awaken.' },
  { id: 'watchman', name: 'The Fallen Watchman', numeral: '02', x: 1500, end: 2750, tone: 'graveyard', description: 'A final watch. A blade left behind.' }
];
export const platforms = [
  { id: 'spawn-ground', x: -200, y: 640, w: 1750, h: 1600, kind: 'earth' },
  { id: 'watchman-ground', x: 1550, y: 640, w: 1200, h: 1600, kind: 'earth' }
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
  { id: 'watchman-standard', type: 'standard', x: 2580, y: 640 }
];
export const items = {
  'rusted-sword': { name: 'Rusted Sword', type: 'sword', slot: 'sword', description: 'The watchman’s worn blade. Its edge is lost, but its purpose remains. A beginning, however humble.' },
  'healing-draught': { name: 'Healing Draught', type: 'supply', description: 'A small warmth against the cold. Restores 45 health. Press Q to drink.' }
};
export const ladders = [];
export const gates = [];
export function regionAt(x, y) { return regions.find(r => x >= r.x && x < r.end) || regions.at(-1); }
export function objectiveFor(state) {
  if(state.inventory.includes('rusted-sword'))return ['Follow the broken procession.', 'Beyond the courtyard, the old road falls away.'];
  if(state.visited.includes('watchman'))return ['Search beside the fallen watchman.', 'A chest glimmers at the end of his watch.'];
  return state.checkpoint === 'spawn-flame' ? ['Follow the ruined arch.', 'The graveyard stretches east.'] : ['Kindle the resting flame.', 'A sanctuary for those who have no grave.'];
}
