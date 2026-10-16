import test from "node:test";
import assert from "node:assert/strict";
import { Game, PHYSICS } from "../src/engine.js";
import { objects, platforms } from "../src/world.js";
import { surfaceHeight } from "../src/terrain.js";

// Drive the real movement simulation rather than estimating jump distances.
function go(g, x, floor, maxFrames = 1500) {
  const support = platforms.find(
    (p) => p.y === floor && x >= p.x && x <= p.x + p.w,
  );
  const targetFloor = support ? surfaceHeight(support, x) : floor;
  for (let frame = 0; frame < maxFrames; frame++) {
    const p = g.player,
      dx = x - (p.x + p.w / 2);
    if (
      Math.abs(dx) < 24 &&
      Math.abs(
        p.y + p.h - (support ? surfaceHeight(support, p.x + p.w / 2) : floor),
      ) < 3 &&
      p.grounded
    )
      return;
    const onThin = platforms.some(
      (s) =>
        s.oneWay &&
        p.x + p.w / 2 >= s.x &&
        p.x + p.w / 2 <= s.x + s.w &&
        Math.abs(p.y + p.h - surfaceHeight(s, p.x + p.w / 2)) < 3,
    );
    const drop =
      p.grounded && targetFloor > p.y + p.h + 3 && Math.abs(dx) < 90 && onThin;
    const jump =
      drop ||
      (p.grounded && (Math.abs(dx) > 65 || targetFloor < p.y + p.h - 3)) ||
      (!p.grounded && p.jumps === 1 && p.vy > -35);
    const brake = (p.vx * Math.abs(p.vx)) / (2 * (p.grounded ? PHYSICS.braking : PHYSICS.airControl));
    g.update(1 / 60, {
      right: dx - brake > 7,
      left: dx - brake < -7,
      jump,
      down: drop,
      // Keep the running approach through flight; walking is now deliberately
      // slower, so releasing sprint early is not a valid long-gap attempt.
      sprint: !p.grounded || Math.abs(dx) > 160,
    });
    g.events.length = 0;
  }
  assert.fail(
    `Cannot reach (${x}, ${floor}); ended at (${g.player.x.toFixed(1)}, ${(g.player.y + g.player.h).toFixed(1)})`,
  );
}
const interact = (g, id) => g.interact(objects.find((o) => o.id === id));

test("playable route from awakening through the tower to the ancient seal", () => {
  const g = new Game();
  go(g, 590, 640);
  g.update(1 / 60);
  assert.equal(g.near?.id, "spawn-flame");
  interact(g, "spawn-flame");
  go(g, 2235, 640);
  interact(g, "watchman-chest");
  for (const [x, y] of [
    [2940, 640],
    [3240, 620],
    [3610, 570],
    [4000, 510],
    [4450, 560],
    [4880, 480],
    [5380, 550],
    [5830, 640],
    [6200, 640],
  ])
    go(g, x, y);
  interact(g, "grounds-flame");
  go(g, 8170, 640);
  g.update(1 / 60);
  assert.ok(g.player.x < 8250);
  interact(g, "dungeon-door");
  assert.ok(!g.state.flags.includes("dungeon-open"));
  for (const [x, y] of [
    [7100, 510],
    [7400, 385],
    [7620, 265],
    [8070, 185],
  ])
    go(g, x, y);
  interact(g, "dungeon-key");
  go(g, 8170, 185);
  for (let i = 0; i < 145; i++) g.update(1 / 60, { down: true });
  go(g, 8200, 640);
  interact(g, "dungeon-door");
  for (const [x, y] of [
    [8500, 665],
    [8870, 795],
    [9240, 925],
    [9600, 1055],
    [10060, 1185],
    [10390, 1200],
    [10800, 1260],
    [11310, 1300],
    [11720, 1380],
    [12400, 1420],
    [13250, 1460],
  ])
    go(g, x, y);
  interact(g, "vigil-flame");
  go(g, 17530, 1460);
  interact(g, "sealed-road");
  assert.equal(g.state.finished, true);
  assert.equal(g.state.deaths, 0);
  assert.equal(g.state.visited.length, 8);
});

test("optional upper sword route is reachable with the actual jump physics", () => {
  const g = new Game();
  go(g, 2950, 640);
  go(g, 3240, 620);
  go(g, 3380, 430);
  go(g, 3670, 295);
  go(g, 4250, 180);
  g.update(1 / 60);
  assert.equal(g.near?.id, "pilgrim-sword-chest");
  interact(g, "pilgrim-sword-chest");
  assert.ok(g.state.inventory.includes("pilgrim-sword"));
});

test("the lower recovery route and both bone pits have a playable escape", () => {
  for (const [start, route] of [
    [
      [4180, 850],
      [
        [5390, 850],
        [5590, 750],
        [5830, 640],
      ],
    ],
    [
      [10300, 1640],
      [
        [10400, 1470],
        [10520, 1340],
        [10800, 1260],
      ],
    ],
    [
      [11200, 1700],
      [
        [11300, 1530],
        [11420, 1380],
        [11720, 1380],
      ],
    ],
  ]) {
    const g = new Game();
    g.state.flags.push("dungeon-open");
    g.player.x = start[0];
    g.player.y = start[1] - g.player.h;
    for (const [x, y] of route) go(g, x, y);
    assert.equal(g.state.deaths, 0);
  }
});

test("armor crypt, supplies alcove and return shortcut can be explored without trapping the player", () => {
  const g = new Game();
  g.state.flags.push("dungeon-open");
  g.player.x = 6200;
  go(g, 6510, 640);
  g.update(1 / 60, { down: true, jump: true });
  for (let i = 0; i < 50; i++) g.update(1 / 60);
  assert.equal(g.player.y + g.player.h, 840);
  interact(g, "armor-chest");
  go(g, 6760, 840);
  for (let i = 0; i < 85; i++) g.update(1 / 60, { up: true });
  go(g, 7000, 640);
  assert.ok(g.state.inventory.includes("worn-armor"));
  g.player.x = 10800;
  g.player.y = 1260 - g.player.h;
  go(g, 11220, 1090);
  assert.equal(g.nearest()?.id, "ossuary-supplies");
  interact(g, "ossuary-supplies");
  g.player.x = 10060;
  g.player.y = 1185 - g.player.h;
  interact(g, "ossuary-lever");
  go(g, 10155, 1185);
  for (let i = 0; i < 240; i++) g.update(1 / 60, { up: true });
  go(g, 9900, 460);
  go(g, 8440, 460);
  go(g, 8170, 640);
  assert.ok(g.player.x < 8250);
  assert.equal(g.state.deaths, 0);
});
