// Timed actions live in simulation time, independent of rendering and save data.
export const ACTIONS = {
  dodge: { duration: .32, recovery: .26 },
  swing: { windup: .17, active: .13, recovery: .23 },
  rest: { kneel: .65, hold: 1.15, rise: .65 },
};
export const swingDuration = .53;
export function beginAction(game, kind, combo = 0) {
  const p = game.player;
  p.action = { kind, time: 0, combo, facing: p.facing, queued: false, struck: false };
  p.buffer = 0;
  game.emit(kind === "swing" ? "sword-draw" : kind === "rest" ? "rest-start" : kind);
}
export function advanceAction(game, dt, input) {
  const p = game.player;
  p.actionCooldown = Math.max(0, p.actionCooldown - dt);
  if (p.action) {
    const a = p.action;
    a.time += dt;
    if (a.kind === "swing") {
      // A deliberate second press queues one return cut, never an infinite loop.
      if (input.attack && a.combo === 0 && a.time >= .12) a.queued = true;
      if (!a.struck && a.time >= ACTIONS.swing.windup) {
        a.struck = true;
        game.emit("sword-swing", { combo: a.combo });
      }
      if (a.time >= swingDuration) {
        if (a.queued) beginAction(game, "swing", 1);
        else { p.action = null; p.actionCooldown = .08; }
      }
    } else if (a.kind === "dodge" && a.time >= ACTIONS.dodge.duration) {
      p.action = null;
      p.actionCooldown = ACTIONS.dodge.recovery;
    } else if (a.kind === "rest") {
      if (!a.restored && a.time >= ACTIONS.rest.kneel) {
        a.restored = true;
        game.state.health = 100;
        game.emit("rest", { name: a.name });
        game.emit("save");
      }
      if (a.time >= ACTIONS.rest.kneel + ACTIONS.rest.hold + ACTIONS.rest.rise)
        p.action = null;
    }
  }
  if (!p.action && p.actionCooldown <= 0 && input.attack && !p.climbing && p.dash <= 0) {
    if (game.state.equipped.sword) beginAction(game, "swing");
    else game.emit("message", { text: "Your hands are empty. Find the watchman’s sword to draw steel." });
  }
}
export function dodgeProtected(p) {
  return p.action?.kind === "dodge" && p.action.time >= .045 && p.action.time < .22;
}
export function restAmount(p) {
  if (p.action?.kind !== "rest") return 0;
  const t = p.action.time, { kneel, hold, rise } = ACTIONS.rest;
  const n = Math.max(0, Math.min(1, t < kneel ? t / kneel : 1 - Math.max(0, t - kneel - hold) / rise));
  return n * n * (3 - 2 * n);
}
// World-space active blade sector. A future enemy system can use this without
// changing the controller; no enemies or damage targets are introduced here.
export function swordStrike(p) {
  const a = p.action;
  if (a?.kind !== "swing" || a.time < .17 || a.time >= .30) return null;
  const t = (a.time - .17) / .13;
  return { x: p.x + p.w / 2, y: p.y + 23, facing: a.facing,
    reach: 58, angle: a.combo ? 1.2 - t * 2.9 : -1.7 + t * 2.9 };
}
