const ROOT = new URL("../assets/graveyard/", import.meta.url);
export class ArtAssets {
  constructor() {
    this.ready = false;
    this.images = {};
    this.rects = {};
  }
  async load(onProgress = () => {}) {
    this.ready = false;
    let completed = 0;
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
      ["atlas.webp", "sky.webp", "flames.webp", "sprites.json"].map(
        async (name) => {
          const value = await get(name);
          if (name.endsWith(".json")) this.rects = value;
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
          onProgress(++completed / 4);
        },
      ),
    );
    const failure = results.find((r) => r.status === "rejected");
    if (failure) throw failure.reason;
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
    this.ready = true;
  }
  sprite(ctx, id, x, y, w, h) {
    const r = this.rects[id];
    if (r) ctx.drawImage(this.images.atlas, ...r, x, y, w, h);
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
