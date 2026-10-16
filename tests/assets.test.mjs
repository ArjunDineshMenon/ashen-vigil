import test from "node:test";
import assert from "node:assert/strict";
import fs from "node:fs";
import { ArtAssets } from "../src/assets.js";
const rects = JSON.parse(
  fs.readFileSync(new URL("../assets/graveyard/sprites.json", import.meta.url)),
);
test("runtime artwork stays inside the 15 MB opening download budget", () => {
  const bytes = [
    "atlas.webp",
    "sky.webp",
    "flames.webp",
    "sprites.json",
    "concept-no-castles.webp",
  ].reduce(
    (n, name) =>
      n +
      fs.statSync(new URL(`../assets/graveyard/${name}`, import.meta.url)).size,
    0,
  );
  assert.ok(bytes < 15 * 1024 * 1024);
  assert.equal(Object.keys(rects).length, 16);
});
test("artwork failure can be retried and only complete valid assets become ready", async () => {
  const fetchBefore = globalThis.fetch,
    ImageBefore = globalThis.Image;
  let fail = true;
  globalThis.Image = class {
    naturalWidth = 1254;
    naturalHeight = 1254;
    async decode() {}
  };
  globalThis.fetch = async (url) => {
    if (String(url).endsWith("atlas.webp") && fail) return { ok: false };
    return {
      ok: true,
      json: async () => structuredClone(rects),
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
    globalThis.fetch = async (url) => ({
      ok: true,
      json: async () => ({ ...rects, head: [1200, 1200, 900, 900] }),
      blob: async () => new Blob(["test"]),
    });
    await assert.rejects(assets.load(), /coordinates/);
    assert.equal(assets.ready, false);
  } finally {
    globalThis.fetch = fetchBefore;
    globalThis.Image = ImageBefore;
  }
});
