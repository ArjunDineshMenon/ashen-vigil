import test from "node:test";
import assert from "node:assert/strict";
import { Game, PHYSICS } from "../src/engine.js";
import { objects } from "../src/world.js";
import { swordStrike, restAmount, dodgeProtected } from "../src/actions.js";
import { twoBone } from "../src/motion.js";
const step = (g, seconds, input = {}, hz = 120) => {
  for (let i = 0; i < Math.round(seconds * hz); i++) g.update(1 / hz, input);
};
function ready() { const g = new Game(); step(g, .1); g.events.length = 0; return g; }
function armed() { const g = ready(); g.state.inventory.push("rusted-sword"); g.equip("rusted-sword"); return g; }

test("30, 60 and 144 Hz produce the same travel and jump trajectory", () => {
  const results = [30, 60, 144].map(hz => {
    const g = ready();
    step(g, .5, { right: true, sprint: true }, hz);
    g.update(1 / hz, { right: true, jump: true });
    for (let i = 1; i < hz / 2; i++) g.update(1 / hz, { right: true });
    return g.player;
  });
  for (const p of results.slice(1)) {
    assert.ok(Math.abs(p.x - results[0].x) < 1e-6);
    assert.ok(Math.abs(p.y - results[0].y) < 1e-6);
    assert.equal(p.vy, results[0].vy);
  }
});
test("high refresh-rate button taps survive until the next simulation tick exactly once", () => {
  const g = ready(); g.update(.001, { jump: true }); g.update(.001, { jump: false });
  assert.equal(g.player.jumps, 0);
  g.update(.01, {});
  assert.equal(g.player.jumps, 1);
  assert.equal(g.events.filter(e => e.type === "jump").length, 1);
});
test("reversing direction brakes through zero and air control preserves momentum", () => {
  const g = ready(); step(g, .4, { right: true, sprint: true });
  g.update(1 / 120, { left: true });
  assert.ok(g.player.vx > 0 && g.player.vx < PHYSICS.sprint);
  g.update(1 / 120, { jump: true });
  const vx = g.player.vx; g.update(1 / 120, { left: true });
  assert.ok(vx - g.player.vx <= PHYSICS.airControl / 120 + .001);
});
test("ground dodge has limited protection, locks direction and cannot pass the dungeon gate", () => {
  const g = ready(); Object.assign(g.player, { x: 8180, y: 586 });
  g.update(1 / 120, { dash: true });
  assert.equal(g.player.action.kind, "dodge"); assert.equal(dodgeProtected(g.player), false);
  step(g, .09, { left: true });
  assert.equal(dodgeProtected(g.player), true); g.damage(20); assert.equal(g.state.health, 100);
  step(g, .2); assert.equal(dodgeProtected(g.player), false);
  assert.ok(g.player.x + g.player.w <= 8250);
  step(g, .05); g.update(1 / 120, { dash: true }); assert.equal(g.player.action, null);
});
test("air dash is limited to one per airtime and landing restores it", () => {
  const g = ready(); g.update(1 / 120, { jump: true, dash: true });
  assert.equal(g.player.airDashed, true);
  step(g, .75); // May land; force another flight for explicit mid-air check.
  Object.assign(g.player, { y: 200, grounded: false, airDashed: true, dash: 0, dashCooldown: 0 });
  g.update(1 / 120, { dash: true }); assert.equal(g.player.dash, 0);
  step(g, 1); assert.equal(g.player.airDashed, false);
});
test("sword needs equipment, has a real active window and a two-press return cut", () => {
  const empty = ready(); empty.update(1 / 120, { attack: true }); assert.equal(empty.player.action, null);
  const g = armed(); g.update(1 / 120, { attack: true });
  assert.equal(swordStrike(g.player), null);
  step(g, .19); assert.ok(swordStrike(g.player));
  const facing = g.player.facing; g.update(1 / 120, { attack: true, left: true });
  assert.equal(g.player.action.facing, facing);
  step(g, .16); assert.equal(swordStrike(g.player), null);
  step(g, .2); assert.equal(g.player.action.combo, 1);
  step(g, .6); assert.equal(g.player.action, null);
  assert.equal(g.events.filter(e => e.type === "sword-swing").length, 2);
});
test("sword recovery prevents dodge/jump cancellation and does not change saved relics", () => {
  const g = armed(), inventory = [...g.state.inventory];
  g.update(1 / 120, { attack: true, dash: true, jump: true });
  assert.equal(g.player.action.kind, "swing"); assert.equal(g.player.dash, 0);
  assert.equal(g.player.jumps, 0); assert.deepEqual(g.state.inventory, inventory);
});
test("rest bows, heals at the kneeling phase, stands up and cannot start in mid-air", () => {
  const g = ready(), flame = objects.find(o => o.id === "spawn-flame");
  g.state.health = 25; g.interact(flame); const x = g.player.x;
  step(g, .4, { right: true, jump: true, attack: true, dash: true });
  assert.equal(g.player.x, x); assert.equal(g.state.health, 25);
  assert.ok(restAmount(g.player) > .4 && restAmount(g.player) < 1);
  step(g, .4); assert.equal(g.state.health, 100); assert.equal(restAmount(g.player), 1);
  assert.equal(g.events.filter(e => e.type === "rest").length, 1);
  step(g, 1.8); assert.equal(g.player.action, null);
  g.update(1 / 120, { jump: true }); g.interact(flame); assert.equal(g.player.action, null);
});
test("stance feet stay fixed to world terrain while the hips advance", () => {
  const g = ready(); step(g, .3, { right: true });
  let plantedPairs = 0;
  for (let i = 0; i < 40; i++) {
    const old = structuredClone(g.player.motion.feet);
    g.update(1 / 120, { right: true });
    for (let f = 0; f < 2; f++) {
      const now = g.player.motion.feet[f];
      if (now.stance && old[f].stance && now.phase > old[f].phase) {
        assert.equal(now.x, old[f].x); assert.equal(now.y, old[f].y); plantedPairs++;
      }
    }
  }
  assert.ok(plantedPairs > 15);
});
test("joint solver stays finite at folded and fully extended limb limits", () => {
  for (const end of [{x:0,y:0}, {x:200,y:0}, {x:8,y:25}]) {
    const knee = twoBone({x:0,y:0}, end, 17, 18);
    assert.ok(Number.isFinite(knee.x) && Number.isFinite(knee.y));
    assert.ok(Math.abs(Math.hypot(knee.x, knee.y) - 17) < 1e-6);
  }
});
