import { surfaceHeight } from "./terrain.js";
export const clamp = (x, lo, hi) => Math.max(lo, Math.min(hi, x));
export function twoBone(start, end, upper, lower, bend = 1) {
  const dx = end.x - start.x, dy = end.y - start.y;
  const distance = clamp(Math.hypot(dx, dy), .001, upper + lower - .001);
  const angle = Math.atan2(dy, dx);
  const offset = Math.acos(clamp((upper * upper + distance * distance - lower * lower) / (2 * upper * distance), -1, 1));
  return { x: start.x + Math.cos(angle + offset * bend) * upper,
    y: start.y + Math.sin(angle + offset * bend) * upper };
}
export function footHeight(solids, x, feet) {
  let result = feet, distance = 16;
  for (const s of solids) {
    if (x < s.x || x > s.x + s.w) continue;
    const y = surfaceHeight(s, x), d = Math.abs(y - feet);
    if (d < distance) { result = y; distance = d; }
  }
  return result;
}
export function updateMotion(p, dt, previousX, wasGrounded, solids) {
  const center = p.x + p.w / 2, floor = p.y + p.h;
  if (!p.motion) p.motion = { phase: 0, lean: 0, compression: 0,
    previousVX: p.vx, feet: [-1, 1].map(side => ({ x: center + side * 6, y: floor, stance: false, phase: 0 })) };
  const m = p.motion, speed = Math.abs(p.vx), moving = p.grounded && speed > 12 && !p.action;
  const run = speed > 240, cycle = run ? 136 : 76, duty = run ? .31 : .55;
  const acceleration = (p.vx - m.previousVX) / dt;
  const targetLean = clamp(p.vx / 1700 + acceleration / 18000, -.32, .32);
  m.lean += (targetLean - m.lean) * (1 - Math.exp(-dt * 12));
  m.previousVX = p.vx;
  const impact = p.land > 0 ? clamp(p.landingSpeed / 1200, .1, 1) * 9 * Math.sin(Math.PI * p.land / .24) : 0;
  m.compression += (impact - m.compression) * (1 - Math.exp(-dt * 24));
  if (moving) m.phase += Math.abs(p.x - previousX) / cycle;
  for (let i = 0; i < 2; i++) {
    const foot = m.feet[i], phase = (m.phase + i * .5) % 1;
    if (!p.grounded || p.climbing || p.action) { foot.stance = false; continue; }
    if (!moving) {
      foot.x += (center + (i ? 6 : -6) - foot.x) * (1 - Math.exp(-dt * 18));
      foot.y = footHeight(solids, foot.x, floor);
      foot.stance = false;
    } else if (phase < duty) {
      if (!foot.stance || !wasGrounded || Math.abs(foot.x - center) > 29)
        foot.x = center + p.facing * 19;
      foot.y = footHeight(solids, foot.x, floor);
      foot.stance = true;
    } else {
      const t = (phase - duty) / (1 - duty);
      foot.x = center + p.facing * (-23 + 42 * t);
      foot.y = footHeight(solids, foot.x, floor) - Math.sin(t * Math.PI) * (run ? 16 : 10);
      foot.stance = false;
    }
    foot.phase = phase;
  }
}
