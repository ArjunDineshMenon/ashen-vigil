import test from "node:test";
import assert from "node:assert/strict";
import { Game, restoreState } from "../src/engine.js";
import { platforms, objects } from "../src/world.js";
import {
  surfaceHeight,
  surfaceSlope,
  MAX_WALKABLE_SLOPE,
} from "../src/terrain.js";
function temporary(platform, run) {
  platforms.push(platform);
  try {
    run(platform);
  } finally {
    platforms.pop();
  }
}
test("walking uphill and downhill keeps feet on the sampled surface", () =>
  temporary(
    {
      id: "slope-test",
      x: 900,
      y: 400,
      w: 500,
      h: 150,
      surface: [
        [0, 0],
        [200, -80],
        [500, 0],
      ],
    },
    (s) => {
      const g = new Game();
      g.player.x = 930;
      g.player.y = surfaceHeight(s, 943) - 54;
      g.player.grounded = true;
      for (const dir of ["right", "left"])
        for (let i = 0; i < 55; i++) {
          g.update(1 / 60, { [dir]: true });
          assert.ok(g.player.grounded);
          assert.ok(
            Math.abs(g.player.y + 54 - surfaceHeight(s, g.player.x + 13)) <
              0.01,
          );
        }
    },
  ));
test("steep terrain blocks walking and can be crossed with a jump", () =>
  temporary(
    {
      id: "steep-test",
      x: 900,
      y: 400,
      w: 350,
      h: 150,
      surface: [
        [0, 0],
        [100, 0],
        [140, -120],
        [350, -120],
      ],
    },
    (s) => {
      const g = new Game();
      g.player.x = 960;
      g.player.y = 346;
      g.player.grounded = true;
      for (let i = 0; i < 90; i++) g.update(1 / 60, { right: true });
      assert.ok(g.player.x < 1040);
      assert.ok(Math.abs(surfaceSlope(s, 1020)) > MAX_WALKABLE_SLOPE);
      g.update(1 / 60, { jump: true, right: true });
      for (let i = 0; i < 23; i++) g.update(1 / 60, { right: true });
      g.update(1 / 60, { jump: true, right: true });
      for (let i = 0; i < 35; i++) g.update(1 / 60, { right: true });
      assert.ok(g.player.x > 1040);
    },
  ));
test("all opening object bases share the physical surface and saved checkpoint IDs remain valid", () => {
  for (const o of objects.filter((o) => o.terrainId)) {
    const s = platforms.find((s) => s.id === o.terrainId);
    assert.equal(o.y, surfaceHeight(s, o.x));
  }
  for (const id of [
    "spawn-flame",
    "wayside-flame",
    "grounds-flame",
    "vigil-flame",
  ]) {
    const g = new Game(restoreState({ version: 1, checkpoint: id }));
    const o = objects.find((o) => o.id === id);
    assert.equal(g.player.x, o.x);
    assert.equal(g.state.checkpoint, id);
  }
});
test("sloped thin ledges support landing and dropping without changing other terrain", () =>
  temporary(
    {
      id: "thin-slope",
      x: 1000,
      y: 400,
      w: 300,
      h: 30,
      oneWay: true,
      surface: [
        [0, 0],
        [100, -15],
        [300, 0],
      ],
    },
    (s) => {
      const g = new Game();
      g.player.x = 1100;
      g.player.y = 250;
      for (let i = 0; i < 30; i++) g.update(1 / 60);
      assert.ok(g.player.grounded);
      assert.equal(g.player.y + 54, surfaceHeight(s, 1113));
      g.update(1 / 60, { down: true, jump: true });
      for (let i = 0; i < 20; i++) g.update(1 / 60);
      assert.ok(g.player.y + 54 > s.y + s.h);
    },
  ));
