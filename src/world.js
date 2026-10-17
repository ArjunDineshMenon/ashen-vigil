import { surfaceHeight } from "./terrain.js";
export const WORLD = {
  width: 17880,
  height: 2350,
  spawn: { x: 300, y: 585 },
  version: 1,
};
export const regions = [
  {
    id: "tomb",
    name: "The Unmarked Tomb",
    numeral: "01",
    x: 0,
    end: 1500,
    tone: "graveyard",
    description: "Where the forgotten awaken.",
  },
  {
    id: "watchman",
    name: "The Fallen Watchman",
    numeral: "02",
    x: 1500,
    end: 2750,
    tone: "graveyard",
    description: "A final watch. A blade left behind.",
  },
  {
    id: "procession",
    name: "The Broken Procession",
    numeral: "03",
    x: 2750,
    end: 6000,
    tone: "graveyard",
    description: "An old road, sundered by the roots.",
  },
  {
    id: "grounds",
    name: "The Bellkeeper’s Grounds",
    numeral: "04",
    x: 6000,
    end: 8400,
    tone: "graveyard",
    description: "A locked descent beneath the old bell.",
  },
  {
    id: "bellkeeper",
    name: "The Bellkeeper’s Tomb",
    numeral: "05",
    x: 7360,
    end: 8250,
    maxY: 420,
    tone: "graveyard",
    description: "The keeper’s key rests above the world.",
  },
  {
    id: "ossuary",
    name: "The Sunken Ossuary",
    numeral: "06",
    x: 8400,
    end: 12600,
    tone: "crypt",
    description: "The city of bones beneath the stones.",
  },
  {
    id: "vigil",
    name: "The Last Vigil",
    numeral: "07",
    x: 12600,
    end: 13800,
    tone: "sanctuary",
    description: "One last flame before the silence breaks.",
  },
  {
    id: "hall",
    name: "The Gatekeeper’s Hall",
    numeral: "08",
    x: 13800,
    end: 17881,
    tone: "arena",
    description: "The sealed road. The keeper’s endless watch.",
  },
];
export const platforms = [
  { id: "spawn-ground", x: -200, y: 640, w: 1750, h: 1600, kind: "earth" },
  { id: "watchman-ground", x: 1550, y: 640, w: 1200, h: 1600, kind: "earth" },
  { id: "procession-start", x: 2750, y: 640, w: 280, h: 210, kind: "stone" },
  {
    id: "procession-1",
    x: 3140,
    y: 620,
    w: 230,
    h: 32,
    kind: "stone",
    oneWay: true,
  },
  {
    id: "procession-2",
    x: 3500,
    y: 570,
    w: 220,
    h: 32,
    kind: "stone",
    oneWay: true,
  },
  {
    id: "procession-3",
    x: 3880,
    y: 510,
    w: 250,
    h: 32,
    kind: "stone",
    oneWay: true,
  },
  {
    id: "procession-4",
    x: 4320,
    y: 560,
    w: 250,
    h: 32,
    kind: "stone",
    oneWay: true,
  },
  {
    id: "procession-5",
    x: 4770,
    y: 480,
    w: 260,
    h: 32,
    kind: "stone",
    oneWay: true,
  },
  {
    id: "procession-6",
    x: 5250,
    y: 550,
    w: 240,
    h: 32,
    kind: "stone",
    oneWay: true,
  },
  { id: "procession-end", x: 5700, y: 640, w: 300, h: 1610, kind: "earth" },
  { id: "recovery-path", x: 2850, y: 850, w: 2850, h: 1400, kind: "earth" },
  {
    id: "recovery-step-1",
    x: 5550,
    y: 750,
    w: 95,
    h: 18,
    kind: "stone",
    oneWay: true,
  },
  {
    id: "upper-route-1",
    x: 3320,
    y: 430,
    w: 130,
    h: 22,
    kind: "stone",
    oneWay: true,
  },
  {
    id: "upper-route-2",
    x: 3610,
    y: 295,
    w: 140,
    h: 22,
    kind: "stone",
    oneWay: true,
  },
  {
    id: "upper-route-cache",
    x: 3930,
    y: 180,
    w: 440,
    h: 32,
    kind: "stone",
    oneWay: true,
  },
  { id: "grounds-west", x: 6000, y: 640, w: 380, h: 1610, kind: "earth" },
  {
    id: "crypt-roof",
    x: 6380,
    y: 640,
    w: 440,
    h: 20,
    kind: "stone",
    oneWay: true,
  },
  { id: "crypt-floor", x: 6380, y: 840, w: 440, h: 1410, kind: "stone" },
  { id: "grounds-east", x: 6820, y: 640, w: 1580, h: 1610, kind: "earth" },
  {
    id: "tower-approach-1",
    x: 7020,
    y: 510,
    w: 160,
    h: 23,
    kind: "stone",
    oneWay: true,
  },
  {
    id: "tower-approach-2",
    x: 7320,
    y: 385,
    w: 180,
    h: 23,
    kind: "stone",
    oneWay: true,
  },
  {
    id: "tower-landing",
    x: 7540,
    y: 265,
    w: 180,
    h: 23,
    kind: "stone",
    oneWay: true,
  },
  {
    id: "bellkeeper-balcony",
    x: 7790,
    y: 185,
    w: 420,
    h: 30,
    kind: "stone",
    oneWay: true,
  },
  ...Array.from({ length: 8 }, (_, i) => ({
    id: `descent-${i}`,
    x: 8400 + i * 180,
    y: 665 + i * 65,
    w: 180,
    h: 1685 - i * 65,
    kind: "crypt",
  })),
  { id: "ossuary-landing-1", x: 9840, y: 1185, w: 360, h: 1165, kind: "crypt" },
  {
    id: "ossuary-broken-1",
    x: 10320,
    y: 1200,
    w: 140,
    h: 25,
    kind: "crypt",
    oneWay: true,
  },
  {
    id: "ossuary-landing-2",
    x: 10580,
    y: 1260,
    w: 560,
    h: 1090,
    kind: "crypt",
  },
  {
    id: "ossuary-broken-2",
    x: 11250,
    y: 1300,
    w: 130,
    h: 25,
    kind: "crypt",
    oneWay: true,
  },
  { id: "ossuary-landing-3", x: 11500, y: 1380, w: 480, h: 970, kind: "crypt" },
  { id: "ossuary-exit", x: 11980, y: 1420, w: 620, h: 930, kind: "crypt" },
  {
    id: "ossuary-cache",
    x: 11080,
    y: 1090,
    w: 260,
    h: 25,
    kind: "crypt",
    oneWay: true,
  },
  { id: "bonepit-floor-1", x: 10200, y: 1640, w: 380, h: 710, kind: "crypt" },
  {
    id: "bonepit-step-1",
    x: 10340,
    y: 1470,
    w: 120,
    h: 22,
    kind: "crypt",
    oneWay: true,
  },
  {
    id: "bonepit-step-2",
    x: 10480,
    y: 1340,
    w: 100,
    h: 22,
    kind: "crypt",
    oneWay: true,
  },
  { id: "bonepit-floor-2", x: 11140, y: 1700, w: 360, h: 650, kind: "crypt" },
  {
    id: "bonepit-step-3",
    x: 11240,
    y: 1530,
    w: 120,
    h: 22,
    kind: "crypt",
    oneWay: true,
  },
  {
    id: "bonepit-step-4",
    x: 11380,
    y: 1380,
    w: 100,
    h: 22,
    kind: "crypt",
    oneWay: true,
  },
  {
    id: "shortcut-bridge",
    x: 8410,
    y: 460,
    w: 1785,
    h: 15,
    kind: "bridge",
    oneWay: true,
    flag: "shortcut-open",
  },
  { id: "vigil-floor", x: 12600, y: 1460, w: 1200, h: 890, kind: "crypt" },
  { id: "arena-floor", x: 13800, y: 1460, w: 4080, h: 890, kind: "crypt" },
  { id: "sealed-road-wall", x: 17600, y: 250, w: 280, h: 2100, kind: "wall" },
];
export const objects = [
  { id: "coffin", type: "coffin", x: 210, y: 640 },
  {
    id: "spawn-flame",
    type: "flame",
    x: 590,
    y: 640,
    name: "The Unmarked Tomb",
  },
  {
    id: "spawn-inscription",
    type: "inscription",
    x: 880,
    y: 640,
    title: "A name erased",
    text: "No name. No epitaph. Only the warmth of a dying flame.\n\nWalk east, wanderer. The dead have kept the road for you.",
  },
  { id: "spawn-arch", type: "arch", x: 1300, y: 640, w: 180, h: 300 },
  { id: "watchman-statue", type: "statue", x: 1800, y: 640, h: 190 },
  { id: "watchman-corpse", type: "corpse", x: 2130, y: 640 },
  {
    id: "watchman-chest",
    type: "chest",
    x: 2235,
    y: 640,
    item: "rusted-sword",
  },
  {
    id: "watchman-inscription",
    type: "inscription",
    x: 2450,
    y: 640,
    title: "The last watch",
    text: "He waited for a dawn that never came.\n\nTake his blade. The earth has no further use for steel.",
  },
  { id: "watchman-standard", type: "standard", x: 2580, y: 640 },
  {
    id: "procession-sign",
    type: "inscription",
    x: 2880,
    y: 640,
    title: "The broken road",
    text: "The procession ended here. Their footsteps did not.\n\nHold Space for a higher jump. Press it again in the air to rise once more. Hold Shift to run. L carries you across a gap.\n\nShould you fall, the lower path will carry you onward. Look up: the patient keep their treasures above.",
  },
  {
    id: "procession-healing",
    type: "chest",
    x: 3240,
    y: 620,
    item: "healing-draught",
  },
  {
    id: "pilgrim-sword-chest",
    type: "chest",
    x: 4260,
    y: 180,
    item: "pilgrim-sword",
  },
  { id: "upper-statue", type: "statue", x: 4030, y: 180, h: 150 },
  {
    id: "broken-column-1",
    type: "column",
    x: 4030,
    y: 510,
    h: 90,
    broken: true,
  },
  {
    id: "broken-column-2",
    type: "column",
    x: 4890,
    y: 480,
    h: 125,
    broken: true,
  },
  {
    id: "wayside-flame",
    type: "flame",
    x: 5390,
    y: 850,
    name: "The Lower Procession",
  },
  { id: "procession-arch", type: "arch", x: 5870, y: 640, w: 150, h: 240 },
  {
    id: "grounds-flame",
    type: "flame",
    x: 6200,
    y: 640,
    name: "The Bellkeeper’s Grounds",
  },
  {
    id: "crypt-entry-sign",
    type: "inscription",
    x: 6400,
    y: 640,
    title: "Beneath the mourners",
    text: "Those who bowed beneath the procession kept what the world discarded.\n\nHold S and press Space to drop through thin ledges. W and S climb ladders.",
  },
  { id: "armor-chest", type: "chest", x: 6510, y: 840, item: "worn-armor" },
  { id: "crypt-corpse", type: "corpse", x: 6650, y: 840 },
  { id: "crypt-torch", type: "torch", x: 6790, y: 790 },
  { id: "bell-tower", type: "tower", x: 7800, y: 640, h: 620 },
  { id: "grounds-standard", type: "standard", x: 7060, y: 640 },
  { id: "dungeon-door", type: "door", x: 8270, y: 640 },
  {
    id: "door-inscription",
    type: "inscription",
    x: 8095,
    y: 640,
    title: "The Sunken Ossuary",
    text: "Only the keeper of the bell may open the way below.\n\nHis key rests above us, with the last of his name. Seek the tomb in the ruined tower.",
  },
  { id: "tower-bell", type: "bell", x: 7615, y: 265 },
  { id: "bellkeeper-sarcophagus", type: "coffin", x: 7860, y: 185 },
  {
    id: "key-inscription",
    type: "inscription",
    x: 7950,
    y: 185,
    title: "The bellkeeper’s charge",
    text: "This key opens the Sunken Ossuary, beneath the eastern arch.\n\nI rang for the living. I rang for the dead. When the last voice fell silent, something below rang back.\n\nThe ladder at the edge of this balcony returns to the sealed entrance.",
  },
  { id: "dungeon-key", type: "key", x: 8070, y: 185 },
  { id: "descent-lantern-1", type: "torch", x: 8640, y: 650 },
  { id: "descent-lantern-2", type: "torch", x: 9100, y: 810 },
  { id: "descent-lantern-3", type: "torch", x: 9620, y: 990 },
  { id: "ossuary-lever", type: "lever", x: 10060, y: 1185 },
  {
    id: "lift-sign",
    type: "inscription",
    x: 9910,
    y: 1185,
    title: "The chain road",
    text: "One chain to bear us down. One chain to bear us home.\n\nThe lever lowers the climbing chain and opens the return bridge above the stairs. Use W and S beside the chain to travel. The bridge leads back west to the dungeon entrance.",
  },
  { id: "pit-bones-1", type: "bones", x: 10390, y: 1640, w: 360 },
  { id: "pit-bones-2", type: "bones", x: 11320, y: 1700, w: 340 },
  {
    id: "ossuary-supplies",
    type: "chest",
    x: 11220,
    y: 1090,
    item: "healing-draught",
    count: 3,
  },
  { id: "ossuary-statue", type: "statue", x: 10900, y: 1260, h: 180 },
  { id: "ossuary-torch-1", type: "torch", x: 10660, y: 1190 },
  { id: "ossuary-torch-2", type: "torch", x: 11790, y: 1300 },
  { id: "ossuary-arch", type: "arch", x: 12380, y: 1420, w: 220, h: 340 },
  { id: "vigil-alcove", type: "sanctuary", x: 13150, y: 1460 },
  {
    id: "vigil-flame",
    type: "flame",
    x: 13250,
    y: 1460,
    name: "The Last Vigil",
  },
  { id: "vigil-statue", type: "statue", x: 13000, y: 1460, h: 240 },
  {
    id: "vigil-inscription",
    type: "inscription",
    x: 13520,
    y: 1460,
    title: "The last vigil",
    text: "Rest here. Beyond this arch, mercy has no name.\n\nThe Gatekeeper holds the sealed road. Those who fell before him return to this flame.\n\nFor now, the hall is silent. Enter freely. The gate will remain open until the encounter is built.",
  },
  { id: "vigil-exit-arch", type: "arch", x: 13740, y: 1460, w: 220, h: 420 },
  { id: "hall-backdrop", type: "hall", x: 15680, y: 1460, w: 3900 },
  ...[14100, 14700, 15300, 15900, 16500, 17100].map((x, i) => ({
    id: `hall-pillar-${i}`,
    type: "great-column",
    x,
    y: 1460,
    h: 850,
  })),
  ...[14380, 15000, 15600, 16200, 16800].map((x, i) => ({
    id: `hall-lantern-${i}`,
    type: "hanging-lantern",
    x,
    y: 1110 + (i % 2) * 40,
  })),
  { id: "hall-left-statue", type: "statue", x: 14050, y: 1460, h: 330 },
  { id: "hall-right-statue", type: "statue", x: 17350, y: 1460, h: 360 },
  { id: "sealed-road", type: "seal", x: 17530, y: 1460 },
  {
    id: "hall-entrance-note",
    type: "inscription",
    x: 13950,
    y: 1460,
    title: "The keeper of the road",
    text: "Five kingdoms passed beneath this arch. None returned.\n\nThe Gatekeeper’s chamber stretches east. Walk its length, and find the ancient seal.\n\nThe dead roam this hall. Beyond the seal, the Gatekeeper still sleeps. The entrance remains open.",
  },
];
export const items = {
  "rusted-sword": {
    name: "Rusted Sword",
    type: "sword",
    slot: "sword",
    description:
      "The watchman’s worn blade. Its edge is lost, but its purpose remains. A beginning, however humble.",
  },
  "healing-draught": {
    name: "Healing Draught",
    type: "supply",
    description:
      "A small warmth against the cold. Restores 45 health. Press Q to drink.",
  },
  "pilgrim-sword": {
    name: "Pilgrim’s Longsword",
    type: "sword",
    slot: "sword",
    description:
      "A well-kept blade concealed above the broken road. Stronger steel for a darker journey. Select it in your inventory and press Enter to equip.",
  },
  "worn-armor": {
    name: "Worn Mourner’s Armor",
    type: "armor",
    slot: "armor",
    description:
      "Iron beneath a mourner’s cloak. Scarred by years of keeping watch over the unquiet dead.",
  },
  "dungeon-key": {
    name: "Dungeon Key",
    type: "key",
    description:
      "A heavy iron key bearing the bellkeeper’s seal. Opens the Sunken Ossuary beneath the eastern arch. Descend the balcony ladder, then use E at the locked entrance.",
  },
};
export const ladders = [
  { id: "crypt-ladder", x: 6760, top: 620, bottom: 840 },
  { id: "tower-ladder", x: 8170, top: 165, bottom: 640, item: "dungeon-key" },
  {
    id: "ossuary-chain",
    x: 10155,
    top: 440,
    bottom: 1185,
    flag: "shortcut-open",
  },
];
export const gates = [
  {
    id: "dungeon-gate",
    x: 8250,
    y: -1000,
    w: 40,
    h: 1640,
    flag: "dungeon-open",
  },
];
export function regionAt(x, y) {
  return (
    regions.find(
      (r) => r.maxY !== undefined && x >= r.x && x < r.end && y <= r.maxY,
    ) ||
    regions.find((r) => r.maxY === undefined && x >= r.x && x < r.end) ||
    regions[0]
  );
}

// Endpoints stay aligned with the established gaps and neighboring regions.
const profiles = {
  "spawn-ground": [
    [0, 0],
    [200, 0],
    [360, -17],
    [430, -17],
    [550, 0],
    [900, 0],
    [1090, -27],
    [1300, 9],
    [1510, 0],
    [1750, 0],
  ],
  "watchman-ground": [
    [0, 0],
    [160, 18],
    [330, -16],
    [450, -12],
    [520, 0],
    [800, 0],
    [1015, -20],
    [1200, 0],
  ],
  "procession-start": [
    [0, 0],
    [90, 9],
    [180, -12],
    [280, 0],
  ],
  "procession-1": [
    [0, 0],
    [75, -7],
    [150, -7],
    [230, 0],
  ],
  "procession-2": [
    [0, 0],
    [65, -9],
    [150, 5],
    [220, 0],
  ],
  "procession-3": [
    [0, 0],
    [85, -8],
    [180, -8],
    [250, 0],
  ],
  "procession-4": [
    [0, 0],
    [95, 7],
    [180, -6],
    [250, 0],
  ],
  "procession-5": [
    [0, 0],
    [90, -8],
    [180, -8],
    [260, 0],
  ],
  "procession-6": [
    [0, 0],
    [70, 6],
    [165, -8],
    [240, 0],
  ],
  "procession-end": [
    [0, 0],
    [100, -14],
    [220, 0],
    [300, 0],
  ],
  "recovery-path": [
    [0, 0],
    [270, 17],
    [550, -16],
    [900, 12],
    [1300, -10],
    [1750, 18],
    [2100, -12],
    [2480, 0],
    [2640, 0],
    [2850, 0],
  ],
  "upper-route-1": [
    [0, 0],
    [50, -7],
    [90, -7],
    [130, 0],
  ],
  "upper-route-2": [
    [0, 0],
    [65, -8],
    [100, -4],
    [140, 0],
  ],
  "upper-route-cache": [
    [0, 0],
    [90, -7],
    [210, 0],
    [330, 0],
    [440, 0],
  ],
};
for (const platform of platforms)
  if (profiles[platform.id]) platform.surface = profiles[platform.id];
for (const object of objects) {
  if (object.x >= 6000) continue;
  const support = platforms.find(
    (p) => p.y === object.y && object.x >= p.x && object.x <= p.x + p.w,
  );
  if (support) {
    object.terrainId = support.id;
    object.y = surfaceHeight(support, object.x);
  }
}
export function objectiveFor(state) {
  if (state.finished)
    return [
      "The seal holds. Your vigil continues.",
      "Explore the paths you missed, or rest at the Last Vigil.",
    ];
  if (state.visited.includes("hall"))
    return [
      "Find the ancient seal.",
      "Cross the burial hall. The Gatekeeper has yet to awaken.",
    ];
  if (state.checkpoint === "vigil-flame")
    return [
      "Enter the Gatekeeper’s Hall.",
      "The great chamber waits beyond the eastern arch.",
    ];
  if (state.visited.includes("vigil"))
    return [
      "Rest at the Last Vigil.",
      "Kindle your checkpoint before entering the hall.",
    ];
  if (state.flags.includes("dungeon-open"))
    return [
      "Descend into the Sunken Ossuary.",
      "Beneath the graveyard, the road continues.",
    ];
  if (state.inventory.includes("dungeon-key"))
    return [
      "Unlock the Sunken Ossuary.",
      "Take the balcony ladder down. The entrance lies east.",
    ];
  if (state.visited.includes("grounds"))
    return [
      "Find the Bellkeeper’s key.",
      "The sealed entrance bears the mark of a bell. Search above.",
    ];
  if (state.inventory.includes("rusted-sword"))
    return [
      "Follow the broken procession.",
      "Beyond the courtyard, the old road falls away.",
    ];
  if (state.visited.includes("watchman"))
    return [
      "Search beside the fallen watchman.",
      "A chest glimmers at the end of his watch.",
    ];
  return state.checkpoint === "spawn-flame"
    ? ["Follow the ruined arch.", "The graveyard stretches east."]
    : ["Kindle the resting flame.", "A sanctuary for those who have no grave."];
}
