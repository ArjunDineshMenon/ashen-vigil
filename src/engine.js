import {
  WORLD,
  platforms,
  objects,
  items,
  ladders,
  gates,
  regionAt,
  regions,
} from "./world.js";
import {
  surfaceHeight,
  surfaceSlope,
  followsSurface,
  MAX_WALKABLE_SLOPE,
} from "./terrain.js";
import { advanceAction, beginAction } from "./actions.js";
import { updateMotion } from "./motion.js";
import { updateCape } from "./cloth.js";
import { resetCombat, updateCombat } from "./combat.js";
export const PHYSICS = {
  gravity: 1850,
  speed: 165,
  sprint: 445,
  acceleration: 1900,
  braking: 2100,
  airControl: 1350,
  jump: 655,
  airJump: 610,
  dash: 730,
  width: 26,
  height: 54,
  maxFall: 1050,
};
export const SAVE_KEY = "ashen-vigil-graveyard-v1";
export function freshState() {
  return {
    version: WORLD.version,
    checkpoint: null,
    health: 100,
    inventory: [],
    equipped: { sword: null, armor: null },
    opened: [],
    flags: [],
    visited: [],
    heals: 0,
    deaths: 0,
    elapsed: 0,
    finished: false,
  };
}
export function restoreState(value) {
  const base = freshState();
  if (!value || value.version !== WORLD.version) return base;
  const validIDs = new Set(objects.map((o) => o.id));
  const s = {
    ...base,
    checkpoint: objects.some(
      (o) => o.id === value.checkpoint && o.type === "flame",
    )
      ? value.checkpoint
      : null,
  };
  s.inventory = Array.isArray(value.inventory)
    ? [...new Set(value.inventory.filter((id) => Object.hasOwn(items, id)))]
    : [];
  s.opened = Array.isArray(value.opened)
    ? value.opened.filter((id) => validIDs.has(id))
    : [];
  s.flags = Array.isArray(value.flags)
    ? value.flags.filter((x) =>
        ["dungeon-open", "shortcut-open", "bell-rung"].includes(x),
      )
    : [];
  s.visited = Array.isArray(value.visited)
    ? [
        ...new Set(
          value.visited.filter((id) => regions.some((r) => r.id === id)),
        ),
      ]
    : [];
  s.heals = Math.max(0, Math.min(99, Math.floor(Number(value.heals) || 0)));
  s.deaths = Math.max(0, Math.floor(Number(value.deaths) || 0));
  s.elapsed = Math.max(0, Number(value.elapsed) || 0);
  s.finished = value.finished === true;
  for (const slot of ["sword", "armor"])
    if (
      s.inventory.includes(value.equipped?.[slot]) &&
      items[value.equipped[slot]]?.slot === slot
    )
      s.equipped[slot] = value.equipped[slot];
  return s;
}
export class Game {
  constructor(state = freshState()) {
    this.state = state;
    this.events = [];
    this.time = 0;
    this.player = this.makePlayer();
    this.camera = {
      x: Math.max(0, this.player.x - 500),
      y: Math.max(-100, this.player.y - 439),
    };
    this.near = null;
    this.particles = [];
    this.particlePool = [];
    this.particleLimit = 120;
    this.shake = 0;
    this.accumulator = 0;
    this.pendingInput = {};
    resetCombat(this);
  }
  makePlayer() {
    const cp = objects.find((o) => o.id === this.state.checkpoint);
    const x = cp?.x ?? WORLD.spawn.x;
    const support = platforms.find(
      (p) => p.id === (cp?.terrainId || (!cp ? "spawn-ground" : null)),
    );
    return {
      x,
      y:
        (support
          ? surfaceHeight(support, x + PHYSICS.width / 2)
          : (cp?.y ?? 640)) - PHYSICS.height,
      vx: 0,
      vy: 0,
      w: PHYSICS.width,
      h: PHYSICS.height,
      facing: 1,
      grounded: true,
      jumps: 0,
      coyote: 0,
      buffer: 0,
      dash: 0,
      dashCooldown: 0,
      drop: 0,
      climbing: false,
      land: 0,
      invulnerable: 0,
      action: null,
      actionCooldown: 0,
      airDashed: false,
      landingSpeed: 0,
      motion: null,
      cape: null,
      weave: null,
      knockback: 0,
    };
  }
  emit(type, data = {}) {
    this.events.push({ type, ...data });
  }
  solids() {
    return platforms
      .filter((p) => !p.flag || this.state.flags.includes(p.flag))
      .concat(
        gates
          .filter((g) => !this.state.flags.includes(g.flag))
          .map((g) => ({ ...g, kind: "gate" })),
      );
  }
  update(dt, input = {}) {
    if (!Number.isFinite(dt) || dt <= 0) return;
    // Keep button edges until a simulation tick consumes them (including >120Hz displays).
    for (const key of ["jump", "jumpRelease", "dash", "attack", "interact", "heal"])
      if (input[key]) this.pendingInput[key] = true;
    this.accumulator += Math.min(dt, .1);
    const tick = 1 / 120;
    while (this.accumulator + 1e-10 >= tick) {
      this.step(tick, { ...input, ...this.pendingInput });
      this.pendingInput = {};
      input = { ...input, jump: false, jumpRelease: false, dash: false,
        attack: false, interact: false, heal: false };
      this.accumulator -= tick;
    }
  }
  step(dt, input) {
    this.time += dt;
    this.state.elapsed += dt;
    const p = this.player;
    const prevY = p.y;
    const wasGrounded = p.grounded;
    const solids = this.solids();
    advanceAction(this, dt, input);
    const locked = !!p.action;
    if (locked) input = { ...input, jump: false, dash: false, up: false,
      down: false, interact: false, sprint: false, heal: false,
      left: p.action.kind === "swing" && input.left,
      right: p.action.kind === "swing" && input.right };
    p.dashCooldown = Math.max(0, p.dashCooldown - dt);
    p.invulnerable = Math.max(0, p.invulnerable - dt);
    p.land = Math.max(0, p.land - dt);
    p.drop = Math.max(0, p.drop - dt);
    this.shake = Math.max(0, this.shake - dt * 20);
    const previousX = p.x;
    if(p.knockback){p.vx+=p.knockback*dt*14;p.knockback*=Math.exp(-dt*14);}
    if (input.jump) p.buffer = 0.14;
    else p.buffer = Math.max(0, p.buffer - dt);
    p.coyote = wasGrounded ? 0.12 : Math.max(0, p.coyote - dt);
    const ladder = ladders.find(
      (l) =>
        (!l.flag || this.state.flags.includes(l.flag)) &&
        (!l.item || this.state.inventory.includes(l.item)) &&
        p.x + p.w > l.x - 20 &&
        p.x < l.x + 40 &&
        p.y + p.h >= l.top &&
        p.y < l.bottom,
    );
    if (ladder && (input.up || input.down) && p.dash <= 0) {
      p.climbing = true;
      p.vx = 0;
      p.vy = 0;
      p.x += (ladder.x - p.w / 2 - p.x) * Math.min(1, dt * 14);
      p.y += (input.down ? 1 : -1) * 205 * dt;
      p.jumps = 0;
    } else if (!ladder || input.left || input.right) p.climbing = false;
    if (locked) p.climbing = false;
    if (p.buffer > 0 && input.down && wasGrounded) {
      p.drop = 0.25;
      p.y += 5;
      p.buffer = 0;
      p.grounded = false;
    } else if (
      p.buffer > 0 &&
      (p.coyote > 0 || p.climbing || p.jumps < 2) &&
      p.dash <= 0 && !locked
    ) {
      const first = p.coyote > 0 || p.climbing;
      p.vy = first ? -PHYSICS.jump : -PHYSICS.airJump;
      p.jumps = first ? 1 : 2;
      p.buffer = 0;
      p.coyote = 0;
      p.grounded = false;
      p.climbing = false;
      this.emit("jump", { air: !first });
      this.burst(p.x + p.w / 2, p.y + p.h, first ? 6 : 15, "#b0c9b2");
    }
    if (input.jumpRelease && p.vy < -230) p.vy *= 0.52;
    if (input.dash && p.dashCooldown <= 0 && p.actionCooldown <= 0 && !locked &&
        (p.grounded || !p.airDashed)) {
      const dodgeDirection = (input.right ? 1 : 0) - (input.left ? 1 : 0);
      if (dodgeDirection) p.facing = dodgeDirection;
      if (p.grounded) beginAction(this, "dodge");
      else { p.dash = 0.17; p.airDashed = true; }
      p.dashCooldown = 0.7;
      p.climbing = false;
      this.emit("dash");
      this.burst(p.x, p.y + 30, 10, "#9fbeb1");
    }
    if (!p.climbing) {
      if (p.action?.kind === "dodge") {
        const t = p.action.time / .32;
        p.vx = p.action.facing * (650 - t * 320);
        p.vy = Math.min(PHYSICS.maxFall, p.vy + PHYSICS.gravity * dt);
      } else if (p.dash > 0) {
        p.dash -= dt;
        p.vx = p.facing * PHYSICS.dash;
        p.vy = 0;
      } else {
        const dir = (input.right ? 1 : 0) - (input.left ? 1 : 0);
        const actionScale = p.action?.kind === "swing" ? (p.grounded ? .26 : .9) : 1;
        const target = dir * (input.sprint ? PHYSICS.sprint : PHYSICS.speed) * actionScale;
        const braking = !dir || Math.sign(p.vx) !== dir;
        const accel = p.grounded ? (braking ? PHYSICS.braking : PHYSICS.acceleration) : PHYSICS.airControl;
        p.vx += Math.max(-accel * dt, Math.min(accel * dt, target - p.vx));
        if (dir && !p.action) p.facing = dir;
        if (p.action?.kind === "rest") p.vx = 0;
        p.vy = Math.min(PHYSICS.maxFall, p.vy + PHYSICS.gravity * dt);
      }
      const wasFollowing = p.grounded && p.vy >= 0 && p.drop <= 0;
      p.x += p.vx * dt;
      if (wasFollowing) {
        const support = solids.find((s) =>
          followsSurface(s, p, previousX, prevY + p.h),
        );
        if (support) p.y = surfaceHeight(support, p.x + p.w / 2) - p.h;
      }
      for (const s of solids) {
        if (s.oneWay || p.x + p.w <= s.x || p.x >= s.x + s.w) continue;
        if (s.surface) {
          const top = surfaceHeight(s, p.x + p.w / 2);
          if (p.y < s.y + s.h && p.y + p.h > top + .05) {
            if (previousX + p.w <= s.x) p.x = s.x - p.w;
            else if (previousX >= s.x + s.w) p.x = s.x + s.w;
            else p.x = previousX;
            p.vx = 0;
          }
        } else if (overlap(p, s)) {
          if (p.vx > 0) p.x = s.x - p.w;
          else if (p.vx < 0) p.x = s.x + s.w;
          p.vx = 0;
        }
      }
      p.x = Math.max(20, Math.min(WORLD.width - p.w - 20, p.x));
      p.y += p.vy * dt;
      p.grounded = false;
      for (const s of solids) {
        if (p.x + p.w <= s.x || p.x >= s.x + s.w) continue;
        const top = surfaceHeight(s, p.x + p.w / 2);
        const oldTop = surfaceHeight(s, previousX + p.w / 2);
        if (s.oneWay && (p.drop > 0 || prevY + p.h > oldTop + 3 || p.vy < 0))
          continue;
        const tolerance = 14 + Math.abs(p.x - previousX) * MAX_WALKABLE_SLOPE;
        if (
          p.vy >= 0 &&
          p.y + p.h >= top &&
          prevY + p.h <= top + tolerance &&
          p.y < s.y + s.h
        ) {
          p.y = top - p.h;
          if (!wasGrounded && p.vy > 200) {
            p.land = .24;
            p.landingSpeed = p.vy;
            this.emit("land", { speed: p.vy });
            this.burst(p.x + p.w / 2, top, 8, "#81988c");
            if (p.vy > 970 && p.y - prevY > 0) this.damage(12);
          }
          p.vy = 0;
          p.grounded =
            Math.abs(surfaceSlope(s, p.x + p.w / 2)) <= MAX_WALKABLE_SLOPE;
          p.jumps = 0;
          p.airDashed = false;
        } else if (
          p.vy < 0 &&
          !s.oneWay &&
          p.y < s.y + s.h &&
          prevY >= s.y + s.h - 1
        ) {
          p.y = s.y + s.h;
          p.vy = 0;
        }
      }
    }
    updateMotion(p, dt, previousX, wasGrounded, solids);
    updateCape(p, dt, this.time, solids);
    if (p.y > WORLD.height) { this.respawn(true); return; }
    updateCombat(this, dt, solids);
    if(this.player!==p)return;
    if (input.heal) this.heal();
    const r = regionAt(p.x + p.w / 2, p.y + p.h);
    if (!this.state.visited.includes(r.id)) {
      this.state.visited.push(r.id);
      this.emit("region", { region: r });
      this.emit("save");
    }
    this.region = r;
    this.near = this.nearest();
    if (input.interact && this.near) this.interact(this.near);
    const viewWidth = this.viewport?.width || 1280,
      viewHeight = 720;
    const look = p.vx * 0.25;
    const tx = Math.max(
      0,
      Math.min(WORLD.width - viewWidth, p.x - viewWidth * 0.42 + look),
    );
    const ty = Math.max(
      -100,
      Math.min(WORLD.height - viewHeight, p.y - viewHeight * 0.61),
    );
    this.camera.x += (tx - this.camera.x) * (1 - Math.exp(-dt * 5));
    this.camera.y += (ty - this.camera.y) * (1 - Math.exp(-dt * 4));
    let alive = 0;
    for (const a of this.particles) {
      a.x += a.vx * dt;
      a.y += a.vy * dt;
      a.vy += a.gravity * dt;
      a.life -= dt;
      if (a.life > 0 && alive < this.particleLimit) this.particles[alive++] = a;
      else this.particlePool.push(a);
    }
    this.particles.length = alive;
  }
  nearest() {
    const p = this.player;
    return (
      objects
        .filter(
          (o) =>
            [
              "flame",
              "chest",
              "key",
              "inscription",
              "door",
              "lever",
              "bell",
              "seal",
            ].includes(o.type) &&
            Math.abs(o.x - (p.x + p.w / 2)) < 83 &&
            Math.abs(o.y - (p.y + p.h)) < 75 &&
            !(o.type === "chest" && this.state.opened.includes(o.id)) &&
            !(o.type === "key" && this.state.inventory.includes("dungeon-key")),
        )
        .sort((a, b) => Math.abs(a.x - p.x) - Math.abs(b.x - p.x))[0] || null
    );
  }
  interact(o) {
    if (o.type === "flame") {
      if (this.player.action || !this.player.grounded) return;
      beginAction(this, "rest");
      this.player.action.name = o.name;
      this.player.facing = o.x >= this.player.x + this.player.w / 2 ? 1 : -1;
      this.player.action.facing = this.player.facing;
      this.player.vx = 0;
      this.state.checkpoint = o.id;
    }
    if (o.type === "inscription")
      this.emit("read", { title: o.title, text: o.text });
    if (o.type === "chest" && !this.state.opened.includes(o.id)) {
      this.state.opened.push(o.id);
      if (o.item === "healing-draught") {
        this.state.heals += o.count || 1;
      } else if (items[o.item]) {
        if (!this.state.inventory.includes(o.item))
          this.state.inventory.push(o.item);
        const slot = items[o.item].slot;
        if (slot && !this.state.equipped[slot])
          this.state.equipped[slot] = o.item;
      }
      this.emit("loot", { item: o.item, count: o.count || 1 });
      this.burst(o.x, o.y - 25, 30, "#debc6c");
    }
    if (o.type === "key" && !this.state.inventory.includes("dungeon-key")) {
      this.state.inventory.push("dungeon-key");
      this.emit("loot", { item: "dungeon-key" });
      this.burst(o.x, o.y - 40, 30, "#d3c07a");
    }
    if (o.type === "door") {
      if (this.state.flags.includes("dungeon-open")) {
        this.emit("message", { text: "The way below stands open." });
      } else if (this.state.inventory.includes("dungeon-key")) {
        this.state.flags.push("dungeon-open");
        this.shake = 7;
        this.emit("door");
        this.emit("message", {
          text: "The ossuary opens. Something stirs far below.",
        });
      } else
        this.emit("message", {
          text: "Locked. A bell is carved into the keyhole.",
        });
    }
    if (o.type === "lever") {
      if (!this.state.flags.includes("shortcut-open")) {
        this.state.flags.push("shortcut-open");
        this.shake = 4;
        this.emit("message", {
          text: "An ancient lift awakens. The way back is restored.",
        });
      } else
        this.emit("message", {
          text: "The shortcut is open. Press W / S beside the lift to ascend or descend.",
        });
    }
    if (o.type === "bell") {
      this.state.flags.push(
        ...(this.state.flags.includes("bell-rung") ? [] : ["bell-rung"]),
      );
      this.shake = 5;
      this.emit("bell");
      this.emit("message", {
        text: "The bell remembers. The graveyard answers.",
      });
    }
    if (o.type === "seal") {
      this.state.finished = true;
      this.emit("complete");
    }
    this.emit("save");
  }
  equip(id) {
    const item = items[id];
    if (item?.slot && this.state.inventory.includes(id)) {
      this.state.equipped[item.slot] = id;
      this.emit("save");
      return true;
    }
    return false;
  }
  damage(amount) {
    if (this.player.invulnerable > 0) return;
    this.player.action = null;
    this.state.health = Math.max(0, this.state.health - amount);
    this.player.invulnerable = 0.8;
    this.emit("hurt");
    if (this.state.health <= 0) this.respawn(true);
  }
  heal() {
    if (this.state.heals <= 0) {
      this.emit("message", {
        text: "No healing draughts. Rest at a flame to restore your health.",
      });
      return;
    }
    if (this.state.health === 100) {
      this.emit("message", { text: "Your health is already full." });
      return;
    }
    this.state.heals--;
    this.state.health = Math.min(100, this.state.health + 45);
    this.burst(this.player.x, this.player.y, 25, "#c8cf98");
    this.emit("message", { text: "Healing draught · health restored" });
    this.emit("save");
  }
  respawn(fell = false) {
    this.state.health = 100;
    if (fell) this.state.deaths++;
    this.player = this.makePlayer();
    resetCombat(this);
    this.camera.x = Math.max(0, this.player.x - 450);
    this.camera.y = Math.max(-100, this.player.y - 400);
    this.emit("respawn", { fell });
    this.emit("save");
  }
  burst(x, y, n, color) {
    for (let i = 0; i < n && this.particles.length < this.particleLimit; i++) {
      const particle = this.particlePool.pop() || {};
      Object.assign(particle, {
        x,
        y,
        vx: (Math.random() - 0.5) * 180,
        vy: -Math.random() * 140,
        gravity: 120,
        life: 0.3 + Math.random() * 0.6,
        maxLife: 1,
        color,
      });
      this.particles.push(particle);
    }
  }
}
export function overlap(a, b) {
  return (
    a.x < b.x + b.w && a.x + a.w > b.x && a.y < b.y + b.h && a.y + a.h > b.y
  );
}
