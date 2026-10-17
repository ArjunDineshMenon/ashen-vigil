import test from "node:test";
import assert from "node:assert/strict";
import fs from "node:fs";
import { ArtAssets, ART_FILES } from "../src/assets.js";
const rects = JSON.parse(
  fs.readFileSync(new URL("../assets/graveyard/sprites.json", import.meta.url)),
);
const depths = JSON.parse(fs.readFileSync(new URL("../assets/graveyard/depths-sprites.json", import.meta.url)));
const undead = JSON.parse(fs.readFileSync(new URL("../assets/graveyard/undead-sprites.json", import.meta.url)));

test("the entire region artwork stays inside the 15 MB download budget", () => {
  const bytes = [...ART_FILES, "concept-no-castles.webp"].reduce(
    (n, name) =>
      n +
      fs.statSync(new URL(`../assets/graveyard/${name}`, import.meta.url)).size,
    0,
  );
  const interfaceBytes = ["parchment", "leather"].reduce((n, id) =>
    n + fs.statSync(new URL(`../assets/interface/${id}.webp`, import.meta.url)).size, 0);
  assert.ok(bytes + interfaceBytes < 15 * 1024 * 1024);
  assert.equal(Object.keys(rects).length, 16);
});
test("artwork failure can be retried and only complete valid assets become ready", async () => {
  const fetchBefore = globalThis.fetch,
    ImageBefore = globalThis.Image;
  let fail = true;
  globalThis.Image = class {
    naturalWidth = 1254;
    naturalHeight = 1448;
    async decode() {}
  };
  globalThis.fetch = async (url) => {
    if (String(url).endsWith("atlas.webp") && fail) return { ok: false };
    return {
      ok: true,
      json: async () => structuredClone(String(url).endsWith("undead-sprites.json") ? undead : String(url).endsWith("depths-sprites.json") ? depths : rects),
      blob: async () => new Blob(["test"]),
    };
  };
  try {
    const assets = new ArtAssets();
    await assert.rejects(assets.load(), /unavailable/);
    assert.equal(assets.ready, false);
    fail = false;
    const progress = [];
    await assets.load((n) => progress.push(n));
    assert.equal(assets.ready, true);
    assert.equal(progress.at(-1), 1);
    let usedSheet;
    assets.sprite({ drawImage: (sheet) => { usedSheet = sheet; } }, "tower", 0, 0, 100, 200);
    assert.equal(usedSheet, assets.images.architecture);
    globalThis.fetch = async (url) => ({
      ok: true,
      json: async () => String(url).endsWith("depths-sprites.json") ? depths : ({ ...rects, head: [1200, 1200, 900, 900] }),
      blob: async () => new Blob(["test"]),
    });
    await assert.rejects(assets.load(), /coordinates/);
    assert.equal(assets.ready, false);
    globalThis.fetch = async (url) => ({
      ok: true,
      json: async () => String(url).endsWith("depths-sprites.json")
        ? { ...depths, pillar: { sheet: "architecture", rect: [1200, 0, 400, 700] } } : rects,
      blob: async () => new Blob(["test"]),
    });
    await assert.rejects(assets.load(), /Depths artwork coordinates/);
    assert.equal(assets.ready, false);
  } finally {
    globalThis.fetch = fetchBefore;
    globalThis.Image = ImageBefore;
  }
});
