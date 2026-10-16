import test from "node:test";
import assert from "node:assert/strict";
import { Game, freshState } from "../src/engine.js";
import { enterOpening, checkpointName } from "../src/entry.js";
import { WORLD, platforms } from "../src/world.js";
import { surfaceHeight } from "../src/terrain.js";

test("a late-game save can enter the textured opening without losing progress", () => {
  const state = {
    ...freshState(), checkpoint: "vigil-flame", finished: true,
    inventory: ["rusted-sword"], opened: ["watchman-chest"],
    flags: ["dungeon-open", "shortcut-open"], health: 63,
    elapsed: 1200, deaths: 3,
  };
  const game = new Game(state);
  const before = structuredClone(state);
  assert.ok(game.camera.x > 12000);
  game.player.vx = 730;
  game.player.dash = 0.2;
  enterOpening(game);
  assert.equal(game.player.x, WORLD.spawn.x);
  assert.equal(game.player.y + game.player.h,
    surfaceHeight(platforms[0], game.player.x + game.player.w / 2));
  assert.equal(game.camera.x, 0);
  assert.equal(game.player.dash, 0);
  assert.deepEqual(game.state, before);
  game.respawn();
  assert.ok(game.player.x > 12000, "the original checkpoint still works");
});

test("entry labels identify the actual saved region", () => {
  assert.equal(checkpointName(freshState()), "The Unmarked Tomb");
  assert.equal(checkpointName({checkpoint: "vigil-flame"}), "The Last Vigil");
  assert.equal(checkpointName({checkpoint: "wayside-flame"}), "The Broken Procession");
});
