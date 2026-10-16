import test from "node:test";
import assert from "node:assert/strict";
import { Game, freshState, restoreState, PHYSICS } from "../src/engine.js";
import { objects, WORLD, platforms } from "../src/world.js";
import { surfaceHeight } from "../src/terrain.js";
const step = (game, n = 60, input = {}) => {
  for (let i = 0; i < n; i++) game.update(1 / 60, input);
};
test("effect bursts stay within the quality budget and reuse expired particles", () => {
  const g = new Game();
  g.particleLimit = 45;
  g.burst(0, 0, 200, "#fff");
  assert.equal(g.particles.length, 45);
  const first = g.particles[0];
  step(g, 90);
  assert.equal(g.particles.length, 0);
  assert.equal(g.particlePool.length, 45);
  g.burst(0, 0, 45, "#fff");
  assert.ok(g.particles.includes(first));
  assert.equal(g.particlePool.length, 0);
});
test("spawn settles safely on the clearing floor", () => {
  const g = new Game();
  step(g);
  assert.equal(
    g.player.y + g.player.h,
    surfaceHeight(platforms[0], g.player.x + g.player.w / 2),
  );
  assert.equal(g.state.health, 100);
  assert.ok(g.player.grounded);
});
test("running accelerates and release brings the player to a stop", () => {
  const g = new Game();
  step(g);
  step(g, 30, { right: true, sprint: true });
  assert.equal(g.player.vx, PHYSICS.sprint);
  const x = g.player.x;
  step(g, 30);
  assert.equal(g.player.vx, 0);
  assert.ok(g.player.x > x);
});
test("jump height responds to release, double jump works, third jump is blocked", () => {
  const a = new Game(),
    b = new Game();
  step(a);
  step(b);
  a.update(1 / 60, { jump: true });
  b.update(1 / 60, { jump: true });
  b.update(1 / 60, { jumpRelease: true });
  step(a, 15);
  step(b, 15);
  assert.ok(a.player.y < b.player.y - 40);
  a.update(1 / 60, { jump: true });
  assert.equal(a.player.jumps, 2);
  step(a, 10);
  const vy = a.player.vy;
  a.update(1 / 60, { jump: true });
  assert.ok(a.player.vy > vy);
});
test("resting restores health and establishes the respawn position", () => {
  const g = new Game();
  step(g);
  g.state.health = 17;
  g.interact(objects.find((o) => o.id === "spawn-flame"));
  assert.equal(g.state.health, 17);
  step(g, 45);
  assert.equal(g.state.health, 100);
  g.player.x = 1000;
  g.player.y = WORLD.height + 10;
  g.update(1 / 60);
  assert.equal(g.player.x, 590);
  assert.equal(g.state.deaths, 1);
});
test("corrupted or incompatible save data is sanitized", () => {
  assert.deepEqual(restoreState({ version: 999 }), freshState());
  const s = restoreState({
    version: 1,
    checkpoint: "nope",
    inventory: ["invalid"],
    opened: ["missing"],
    heals: -100,
    equipped: { sword: "invalid" },
    flags: ["admin"],
  });
  assert.equal(s.checkpoint, null);
  assert.deepEqual(s.inventory, []);
  assert.equal(s.heals, 0);
  assert.deepEqual(s.flags, []);
});
test("first sword chest grants and equips its loot only once", () => {
  const g = new Game();
  const chest = objects.find((o) => o.id === "watchman-chest");
  g.interact(chest);
  g.interact(chest);
  assert.deepEqual(g.state.inventory, ["rusted-sword"]);
  assert.equal(g.state.equipped.sword, "rusted-sword");
  assert.equal(g.state.opened.length, 1);
  const loaded = restoreState(JSON.parse(JSON.stringify(g.state)));
  assert.equal(loaded.equipped.sword, "rusted-sword");
});
test("ossuary gate blocks movement until the tower key is collected and used", () => {
  const g = new Game();
  g.player.x = 8190;
  g.player.y = 586;
  step(g, 60, { right: true });
  assert.ok(g.player.x + g.player.w <= 8250);
  const door = objects.find((o) => o.type === "door");
  g.interact(door);
  assert.ok(!g.state.flags.includes("dungeon-open"));
  g.interact(objects.find((o) => o.type === "key"));
  g.interact(door);
  assert.ok(g.state.flags.includes("dungeon-open"));
  step(g, 60, { right: true });
  assert.ok(g.player.x > 8290);
});
test("ladder can be exited sideways instead of trapping the player", () => {
  const g = new Game();
  g.player.x = 6750;
  g.player.y = 720;
  g.update(1 / 60, { up: true });
  assert.ok(g.player.climbing);
  g.update(1 / 60, { left: true });
  assert.ok(!g.player.climbing);
  assert.ok(g.player.vx < 0);
});
test("shortcut is unavailable until the lever is pulled, then persists", () => {
  const g = new Game();
  assert.ok(!g.solids().some((s) => s.id === "shortcut-bridge"));
  g.interact(objects.find((o) => o.type === "lever"));
  assert.ok(g.solids().some((s) => s.id === "shortcut-bridge"));
  const copy = new Game(restoreState(g.state));
  assert.ok(copy.solids().some((s) => s.id === "shortcut-bridge"));
  copy.player.x = 10150;
  copy.player.y = 800;
  copy.update(1 / 60, { up: true });
  assert.ok(copy.player.climbing);
});
test("healing supplies are collected once and are consumed only when injured", () => {
  const g = new Game();
  const chest = objects.find((o) => o.id === "ossuary-supplies");
  g.interact(chest);
  g.interact(chest);
  assert.equal(g.state.heals, 3);
  g.heal();
  assert.equal(g.state.heals, 3);
  g.state.health = 40;
  g.heal();
  assert.equal(g.state.health, 85);
  assert.equal(g.state.heals, 2);
});
test("Last Vigil supersedes earlier checkpoints and survives reload", () => {
  const g = new Game();
  step(g);
  g.interact(objects.find((o) => o.id === "spawn-flame"));
  step(g, 160);
  g.player.x = 13250;
  g.player.y = 1460 - g.player.h;
  step(g);
  g.interact(objects.find((o) => o.id === "vigil-flame"));
  const loaded = new Game(restoreState(g.state));
  assert.equal(loaded.player.x, 13250);
  assert.equal(loaded.player.y + loaded.player.h, 1460);
});
test("the hall remains freely explorable and the sealed road ends the map", () => {
  const g = new Game();
  g.state.flags.push("dungeon-open");
  g.player.x = 13900;
  g.player.y = 1406;
  step(g, 650, { right: true, sprint: true });
  assert.ok(g.player.x > 17400);
  assert.ok(g.player.x + g.player.w <= 17600);
  g.interact(objects.find((o) => o.type === "seal"));
  assert.equal(g.state.finished, true);
  assert.ok(g.events.some((e) => e.type === "complete"));
  step(g, 650, { left: true, sprint: true });
  assert.ok(g.player.x < 13800);
});
