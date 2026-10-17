// Render the production Canvas scene locally. No browser or user save is accessed.
import fs from "node:fs/promises";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { createCanvas, loadImage } from "@napi-rs/canvas";
import { Renderer } from "../src/depths.js";
import { ART_FILES } from "../src/assets.js";
import { Game, freshState } from "../src/engine.js";
import { WORLD, regionAt } from "../src/world.js";

export const VIEWS = {
  grounds: { x: 6790, feet: 640 },
  tower: { x: 7990, feet: 185, key: false },
  descent: { x: 9320, feet: 990 },
  ossuary: { x: 11010, feet: 1260 },
  sanctuary: { x: 13320, feet: 1460 },
  hall: { x: 15400, feet: 1460 },
  seal: { x: 17460, feet: 1460 },
};

export async function createHarness(quality = "standard") {
  globalThis.innerWidth = 1366;
  globalThis.innerHeight = 768;
  globalThis.devicePixelRatio = 1;
  globalThis.window = { addEventListener() {}, devicePixelRatio: 1 };
  globalThis.document = { createElement: () => createCanvas(1, 1) };
  const canvas = createCanvas(1366, 768);
  const renderer = new Renderer(canvas);
  renderer.setQuality(quality);
  for (const file of ART_FILES.filter((n) => n.endsWith("webp"))) {
    const image = await loadImage(await fs.readFile(new URL(`../assets/graveyard/${file}`, import.meta.url)));
    renderer.assets.images[file.split(".")[0]] = image;
  }
  renderer.assets.rects = JSON.parse(await fs.readFile(new URL("../assets/graveyard/sprites.json", import.meta.url)));
  const extra = { ...JSON.parse(await fs.readFile(new URL("../assets/graveyard/depths-sprites.json", import.meta.url))), ...JSON.parse(await fs.readFile(new URL("../assets/graveyard/undead-sprites.json", import.meta.url))) };
  for (const [id, { sheet, rect }] of Object.entries(extra)) {
    renderer.assets.rects[id] = rect;
    renderer.assets.sheets[id] = sheet;
  }
  renderer.assets.ready = true;
  renderer.prepare();
  return { renderer, canvas };
}

export function sceneGame(view, flags = ["dungeon-open", "shortcut-open"]) {
  const game = new Game(freshState());
  game.state.flags = flags;
  game.state.inventory = ["rusted-sword", "worn-armor", "dungeon-key"];
  if (view.key === false) game.state.inventory = game.state.inventory.filter((id) => id !== "dungeon-key");
  game.state.equipped = { sword: "rusted-sword", armor: "worn-armor" };
  game.state.checkpoint = "vigil-flame";
  Object.assign(game.player, { x: view.x, y: view.feet - 54, grounded: true });
  game.camera = { x: Math.min(WORLD.width - 1280, Math.max(0, view.x - 550)), y: Math.max(-100, view.feet - 493) };
  game.region = regionAt(view.x, view.feet);
  game.time = 13.4;
  return game;
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const { renderer, canvas } = await createHarness();
  const target = process.argv.find((n) => n.startsWith("--scene="))?.split("=")[1];
  const out = "artifacts/region-upgrade";
  await fs.mkdir(out, { recursive: true });
  for (const [name, view] of Object.entries(VIEWS)) {
    if (target && target !== name) continue;
    const game = sceneGame(view);
    renderer.draw(game);
    await fs.writeFile(`${out}/${name}.jpg`, canvas.toBuffer("image/jpeg", 93));
    console.log(`${name}: ${renderer.weight === 1 ? "textured" : "legacy/transition"}, ${renderer.cache.size} cached chunks`);
  }
}
