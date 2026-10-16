import test from "node:test";
import assert from "node:assert/strict";
import { createHarness, sceneGame, VIEWS } from "../scripts/render-region.mjs";
import { Renderer as LegacyRenderer } from "../src/renderer.js";
import { objects } from "../src/world.js";

test("every region renders textured artwork without changing saved state or exceeding the terrain cache", async () => {
  const { renderer, canvas } = await createHarness();
  const objectBefore = LegacyRenderer.prototype.object;
  const platformBefore = LegacyRenderer.prototype.platform;
  LegacyRenderer.prototype.object = function(o) {
    assert.ok(o.x < 6000, `late prop ${o.id} fell back to flat artwork`);
    return objectBefore.call(this, o);
  };
  LegacyRenderer.prototype.platform = function(p) {
    assert.ok(p.x < 6000, `late platform ${p.id} fell back to flat artwork`);
    return platformBefore.call(this, p);
  };
  try {
    const opening = [{ x: 300, feet: 623 }, { x: 2150, feet: 640 }, { x: 3550, feet: 510 }];
    for (const view of [...opening, ...Object.values(VIEWS)]) {
      const game = sceneGame(view);
      const stateBefore = structuredClone(game.state);
      renderer.draw(game);
      assert.equal(renderer.weight, 1);
      assert.deepEqual(game.state, stateBefore);
      assert.ok(renderer.cache.size <= 36);
      const data = canvas.getContext("2d").getImageData(0, 0, canvas.width, canvas.height).data;
      let detailed = 0;
      for (let i = 0; i < data.length; i += 4 * 41)
        if (Math.max(data[i], data[i+1], data[i+2]) > 35) detailed++;
      assert.ok(detailed > 1000, "the scene should contain lit material detail rather than an empty frame");
    }
    assert.equal(renderer.cache.size, 36);
    assert.ok(![...renderer.cache.keys()].some((key) => key.startsWith("spawn-ground:")));
  } finally {
    LegacyRenderer.prototype.object = objectBefore;
    LegacyRenderer.prototype.platform = platformBefore;
  }
});

test("hall architecture follows horizontal and vertical camera motion in world coordinates", async () => {
  const { renderer } = await createHarness();
  const game = sceneGame(VIEWS.hall);
  const positions = [];
  const original = renderer.assets.sprite.bind(renderer.assets);
  renderer.assets.sprite = (ctx, id, x, y, w, h) => {
    if (id === "pillar" && Math.abs(x + w / 2 - 15300) < 1) {
      const m = ctx.getTransform();
      positions.push({ x: m.a * x + m.c * y + m.e, y: m.b * x + m.d * y + m.f });
    }
    original(ctx, id, x, y, w, h);
  };
  renderer.draw(game);
  game.camera.x += 160; game.camera.y += 75;
  renderer.draw(game);
  assert.equal(positions.length, 2);
  assert.ok(Math.abs(positions[1].x - positions[0].x + 160 * renderer.scale) < .01);
  assert.ok(Math.abs(positions[1].y - positions[0].y + 75 * renderer.scale) < .01);
});

test("unlocking the ossuary lifts its textured gate, with Standard and Low retaining the same props", async () => {
  const { renderer } = await createHarness();
  const game = sceneGame({ x: 8150, feet: 640 }, []);
  const gates = [];
  const original = renderer.assets.sprite.bind(renderer.assets);
  renderer.assets.sprite = (ctx, id, x, y, w, h) => {
    if (id === "iron-gate") gates.push(y);
    original(ctx, id, x, y, w, h);
  };
  renderer.draw(game);
  game.interact(objects.find((o) => o.id === "dungeon-door"));
  renderer.draw(game);
  renderer.setQuality("low");
  renderer.draw(game);
  assert.ok(game.state.flags.includes("dungeon-open"));
  assert.equal(gates.length, 3);
  assert.equal(gates[1] - gates[0], -210);
  assert.equal(gates[2], gates[1]);
  assert.equal(game.particleLimit, 45);
});
