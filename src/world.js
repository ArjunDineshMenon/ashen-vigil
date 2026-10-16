export const WORLD = { width: 1550, height: 2050, spawn: {x: 300, y: 585}, version: 1 };
export const regions = [
  { id: 'tomb', name: 'The Unmarked Tomb', numeral: '01', x: 0, end: 1550, tone: 'graveyard', description: 'Where the forgotten awaken.' }
];
export const platforms = [
  { id: 'spawn-ground', x: -200, y: 640, w: 1750, h: 1600, kind: 'earth' }
];
export const objects = [
  { id: 'coffin', type: 'coffin', x: 210, y: 640 },
  { id: 'spawn-flame', type: 'flame', x: 590, y: 640, name: 'The Unmarked Tomb' },
  { id: 'spawn-inscription', type: 'inscription', x: 880, y: 640, title: 'A name erased', text: 'No name. No epitaph. Only the warmth of a dying flame.\n\nWalk east, wanderer. The dead have kept the road for you.' },
  { id: 'spawn-arch', type: 'arch', x: 1300, y: 640, w: 180, h: 300 }
];
export const items = {};
export const ladders = [];
export const gates = [];
export function regionAt(x, y) { return regions.find(r => x >= r.x && x < r.end) || regions.at(-1); }
export function objectiveFor(state) {
  return state.checkpoint === 'spawn-flame' ? ['Follow the ruined arch.', 'The graveyard stretches east.'] : ['Kindle the resting flame.', 'A sanctuary for those who have no grave.'];
}
