import { twoBone, clamp } from "./motion.js";
import { restAmount, swordStrike } from "./actions.js";

// All joints are measured from the feet. Textured limb slices rotate around
// joints, while the two-link solver keeps planted boots on the sampled surface.
export function drawTraveler(renderer, p) {
  const c = renderer.ctx, a = renderer.assets, m = p.motion;
  const center = p.x + p.w / 2, feet = p.y + p.h;
  const rest = restAmount(p), roll = p.action?.kind === "dodge";
  const attack = p.action?.kind === "swing" ? p.action : null;
  const moving = p.grounded && Math.abs(p.vx) > 12 && !p.action;
  const phase = (m?.phase || 0) * Math.PI * 2;
  const bob = moving ? Math.cos(phase * 2) * 1.3 : Math.sin(renderer.time * 2.1) * .45;
  const hip = { x: rest * 5, y: -27 + (m?.compression || 0) + rest * 15 + bob };
  const facing = attack?.facing || p.facing;
  renderer.shadow(center, feet, roll ? 25 : 18, p.grounded ? .6 : .12);
  c.save(); c.translate(center, feet); c.scale(facing, 1);
  c.globalAlpha = renderer.weight;
  if (p.invulnerable > 0 && Math.floor(renderer.time * 18) % 2) c.globalAlpha *= .6;
  if (roll) {
    c.translate(0, -20);
    c.rotate(p.action.time / .32 * Math.PI * 2);
    c.translate(0, 20);
    hip.y = -20;
  }
  function segment(id, from, to, width, half = 0, shade = false) {
    const rect = a.rects[id], length = Math.hypot(to.x - from.x, to.y - from.y);
    c.save(); c.translate(from.x, from.y);
    c.rotate(Math.atan2(to.y - from.y, to.x - from.x) - Math.PI / 2);
    c.drawImage(a.images.atlas, rect[0], rect[1] + rect[3] * half / 2,
      rect[2], rect[3] / 2, -width / 2, -1, width, length + 2);
    if (shade) { c.fillStyle = "#02070a55"; c.fillRect(-width / 2, 0, width, length); }
    c.restore();
  }
  function leg(i) {
    let foot = { x: i ? 7 : -7, y: -1 };
    if (p.grounded && m && !rest && !roll && !p.climbing) {
      foot = { x: (m.feet[i].x - center) * facing, y: m.feet[i].y - feet - 1 };
    } else if (rest) foot = { x: (i ? 17 : -13), y: -1 };
    else if (roll) foot = { x: i ? 12 : -14, y: -12 };
    else if (p.climbing) foot = { x: i ? 9 : -8, y: -8 - (Math.sin(renderer.time * 8 + i * Math.PI) + 1) * 9 };
    else if (p.jumps === 2 && p.vy < 0) foot = { x: i ? 16 : -13, y: i ? -18 : -7 };
    else foot = { x: i ? 13 : -9, y: p.vy < 0 ? (i ? -9 : -16) : (i ? -4 : -9) };
    const root = { x: hip.x + (i ? 3 : -3), y: hip.y };
    const knee = rest ? { x: i ? 16 : -1, y: -3 } : twoBone(root, foot, 17, 18, -1);
    segment("leg", root, knee, 9, 0, !i);
    segment("leg", knee, foot, 8, 1, !i);
    c.fillStyle = i ? "#292e2c" : "#141d21";
    c.beginPath(); c.ellipse(foot.x + 2, foot.y - 1, 5.2, 2.2, -.06, 0, Math.PI * 2); c.fill();
    c.strokeStyle = "#77817a88"; c.lineWidth = .6;
    c.beginPath(); c.moveTo(foot.x - 2, foot.y); c.lineTo(foot.x + 6, foot.y); c.stroke();
  }
  leg(0); leg(1);
  const attackLean = attack ? (attack.time < .17 ? -.2 * attack.time / .17
    : attack.time < .30 ? -.2 + .5 * (attack.time - .17) / .13
    : .3 * (1 - clamp((attack.time - .30) / .23, 0, 1))) : 0;
  const lean = (m?.lean || 0) * facing + rest * .68 + (roll ? .6 : 0) + attackLean;
  c.save(); c.translate(hip.x, hip.y); c.rotate(lean);
  // A hanging rear cloak follows gait and acceleration without moving the feet.
  c.save(); c.beginPath(); c.moveTo(-9, -17); c.lineTo(9, -15);
  c.quadraticCurveTo(-5, 9, -15 - Math.abs(p.vx) * .012, 17 + Math.sin(phase - .6) * 2);
  c.lineTo(-15, 9); c.closePath(); c.clip();
  a.sprite(c, "torso", -24, -19, 40, 43); c.restore();
  a.sprite(c, "torso", -14, -20, 28, 30);
  c.save(); c.translate(0, -22); c.rotate(rest * .3);
  a.sprite(c, "head", -10, -13, 21, 21); c.restore();
  if (renderer.game.state.equipped.armor) {
    c.fillStyle = "#9c9f8b70"; c.beginPath(); c.ellipse(7, -15, 6, 4, -.3, 0, Math.PI * 2); c.fill();
    c.strokeStyle = "#bcb89b88"; c.lineWidth = .7; c.stroke();
  }
  c.restore();
  const shoulder = { x: hip.x + 7 + Math.sin(lean) * 16, y: hip.y - Math.cos(lean) * 16 };
  let hand = { x: 11 - Math.sin(phase) * (moving ? 6 : 0), y: hip.y + 8 };
  let angle = .85;
  if (attack) {
    const t = attack.time;
    if (t < .17) angle = .85 + (-2.15 - .85) * Math.sin(t / .17 * Math.PI / 2);
    else if (t < .30) angle = swordStrike(p).angle;
    else angle = (attack.combo ? -1.7 : 1.2) + (.85 - (attack.combo ? -1.7 : 1.2)) * clamp((t - .30) / .23, 0, 1);
    if (attack.combo && t < .17) angle = .85 + .35 * Math.sin(t / .17 * Math.PI / 2);
    hand = { x: shoulder.x + Math.cos(angle) * 18, y: shoulder.y + Math.sin(angle) * 18 };
  } else if (rest) hand = { x: 17, y: -9 };
  else if (roll) hand = { x: 11, y: -21 };
  else if (p.climbing) hand = { x: 12, y: -44 - Math.sin(renderer.time * 8) * 7 };
  else if (!p.grounded) hand = { x: p.jumps === 2 ? 22 : 17, y: p.vy < 0 ? shoulder.y - 2 : shoulder.y + 8 };
  const elbow = twoBone(shoulder, hand, 12, 13, 1);
  segment("arm", shoulder, elbow, 8); segment("arm", elbow, hand, 7, 1);
  c.fillStyle = "#74736a"; c.beginPath(); c.arc(hand.x, hand.y, 2.5, 0, Math.PI * 2); c.fill();
  if (renderer.game.state.equipped.sword) {
    c.save();
    if (rest || roll || p.climbing) { c.translate(-10, hip.y + 2); c.rotate(-1.95); c.scale(.85, .85); }
    else { c.translate(hand.x, hand.y); c.rotate(angle); }
    const blade = c.createLinearGradient(0, -2, 0, 2);
    blade.addColorStop(0, "#a9b1b0"); blade.addColorStop(.45, "#d5d3bf"); blade.addColorStop(.6, "#666b69"); blade.addColorStop(1, "#323f42");
    c.fillStyle = blade; c.beginPath(); c.moveTo(4, -2); c.lineTo(32, -1.4); c.lineTo(39, 0); c.lineTo(32, 1.4); c.lineTo(4, 2); c.closePath(); c.fill();
    c.strokeStyle = "#a88b54"; c.lineWidth = 2; c.beginPath(); c.moveTo(3, -6); c.lineTo(3, 6); c.stroke();
    c.strokeStyle = "#554032"; c.lineWidth = 3; c.beginPath(); c.moveTo(-5, 0); c.lineTo(3, 0); c.stroke(); c.restore();
    if (swordStrike(p)) {
      c.save(); c.translate(shoulder.x, shoulder.y); c.strokeStyle = "#d4dec944"; c.lineWidth = 2;
      c.beginPath(); c.arc(0, 0, 53, angle - (attack.combo ? -.35 : .35), angle, !!attack.combo); c.stroke(); c.restore();
    }
  }
  c.restore();
}
