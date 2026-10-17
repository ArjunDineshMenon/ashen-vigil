const ROOT = new URL("../assets/graveyard/", import.meta.url);
export const ART_FILES = ["atlas.webp", "sky.webp", "flames.webp", "sprites.json",
  "architecture.webp", "details.webp", "vaults.webp", "depths-sprites.json", "undead.webp", "undead-sprites.json"];
const DEPTH_SPRITES = ["tower", "burial-bay", "pillar", "sealed-door", "bell",
  "sarcophagus", "pedestal", "iron-gate", "bones", "chain", "sconce", "balustrade",
  "masonry", "slabs", "rubble", "banner", "ladder", "bridge", "memorial", "lantern"];
export class ArtAssets {
  constructor() {
    this.ready = false;
    this.images = {};
    this.rects = {};
    this.sheets = {};
  }
  async load(onProgress = () => {}) {
    this.ready = false;
    let completed = 0;
    let openingRects, depthRects, undeadRects;
    const get = async (name) => {
      const controller = new AbortController();
      const timeout = setTimeout(() => controller.abort(), 15000);
      try {
        const response = await fetch(new URL(name, ROOT), {
          signal: controller.signal,
        });
        if (!response.ok) throw new Error(`Artwork unavailable: ${name}`);
        return name.endsWith(".json")
          ? await response.json()
          : await response.blob();
      } finally {
        clearTimeout(timeout);
      }
    };
    const results = await Promise.allSettled(
      ART_FILES.map(
        async (name) => {
          const value = await get(name);
          if (name === "sprites.json") openingRects = value;
          else if (name === "depths-sprites.json") depthRects = value;
          else if (name === "undead-sprites.json") undeadRects = value;
          else {
            const url = URL.createObjectURL(value),
              image = new Image();
            try {
              image.src = url;
              await image.decode();
              this.images[name.split(".")[0]] = image;
            } finally {
              URL.revokeObjectURL(url);
            }
          }
          onProgress(++completed / ART_FILES.length);
        },
      ),
    );
    const failure = results.find((r) => r.status === "rejected");
    if (failure) throw failure.reason;
    this.rects = { ...openingRects };
    this.sheets = {};
    const required = [
      "tree",
      "tree-narrow",
      "rock",
      "earth",
      "grave",
      "cross",
      "statue",
      "arch",
      "coffin",
      "chest",
      "grass",
      "roots",
      "torso",
      "head",
      "arm",
      "leg",
    ];
    if (required.some((id) => !this.rects[id]))
      throw new Error("Artwork atlas is incomplete");
    const atlas = this.images.atlas;
    if (
      atlas.naturalWidth > 2048 ||
      atlas.naturalHeight > 2048 ||
      Object.values(this.rects).some(
        (r) =>
          !Array.isArray(r) ||
          r.length !== 4 ||
          r.some((n) => !Number.isFinite(n)) ||
          r[0] < 0 ||
          r[1] < 0 ||
          r[2] <= 0 ||
          r[3] <= 0 ||
          r[0] + r[2] > atlas.naturalWidth ||
          r[1] + r[3] > atlas.naturalHeight,
      )
    )
      throw new Error("Artwork atlas coordinates are invalid");
    if (DEPTH_SPRITES.some((id) => !depthRects?.[id]))
      throw new Error("Depths artwork atlas is incomplete");
    for (const id of DEPTH_SPRITES) {
      const { sheet, rect: r } = depthRects[id];
      const image = this.images[sheet];
      if (!["architecture", "details"].includes(sheet) || !image ||
        image.naturalWidth > 2048 || image.naturalHeight > 2048 ||
        !Array.isArray(r) || r.length !== 4 || r.some((n) => !Number.isFinite(n)) ||
        r[0] < 0 || r[1] < 0 || r[2] <= 0 || r[3] <= 0 ||
        r[0] + r[2] > image.naturalWidth || r[1] + r[3] > image.naturalHeight)
        throw new Error("Depths artwork coordinates are invalid");
      this.rects[id] = r;
      this.sheets[id] = sheet;
    }
    const undeadIDs = ["fist-head","axe-head","bow-head","fist-torso","axe-torso","bow-torso","undead-arm","undead-leg","cape-cloth","cleaver","bow","arrow"];
    for(const id of undeadIDs) {
      const entry=undeadRects?.[id], r=entry?.rect, image=this.images.undead;
      if(entry?.sheet!=="undead" || !image || image.naturalWidth>2048 || image.naturalHeight>2048 ||
        !Array.isArray(r)||r.length!==4||r.some(n=>!Number.isFinite(n))||r[0]<0||r[1]<0||r[2]<=0||r[3]<=0||
        r[0]+r[2]>image.naturalWidth||r[1]+r[3]>image.naturalHeight) throw new Error("Undead artwork coordinates are invalid");
      this.rects[id]=r; this.sheets[id]="undead";
    }
    this.ready = true;
  }
  sprite(ctx, id, x, y, w, h) {
    const r = this.rects[id];
    if (r) ctx.drawImage(this.images[this.sheets[id] || "atlas"], ...r, x, y, w, h);
  }
  cutout(id) {
    const r = this.rects[id],
      canvas = document.createElement("canvas");
    canvas.width = r[2];
    canvas.height = r[3];
    this.sprite(canvas.getContext("2d"), id, 0, 0, r[2], r[3]);
    return canvas;
  }
}
