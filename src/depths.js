import { Renderer as OpeningRenderer } from "./cinematic.js";
import { ladders } from "./world.js";
import { surfaceHeight } from "./terrain.js";

const clamp = (n, a = 0, b = 1) => Math.max(a, Math.min(b, n));
const noise = (n) => { const x = Math.sin(n * 127.1 + 311.7) * 43758.5453; return x - Math.floor(x); };

export class Renderer extends OpeningRenderer {
  constructor(canvas) {
    super(canvas);
    this.outdoorEnd = 8400;
    this.cinematicEnd = 8400;
    this.bellRangAt = -100;
  }
  prepare() {
    super.prepare();
    this.masonry = this.texturePattern("masonry");
    this.slabs = this.texturePattern("slabs");
  }
  textureWeight(game) { return clamp((this.cinematicEnd - game.camera.x) / 400); }
  texturedPlatform(p) { return p.x < this.cinematicEnd; }
  texturedObject(o) { return o.x < this.cinematicEnd; }
  prop(id, x, y, w, h, alpha = 1) {
    const c = this.ctx;
    c.save();
    c.globalAlpha *= alpha;
    this.assets.sprite(c, id, x - w / 2, y - h, w, h);
    c.restore();
  }
  light(x, y, radius, alpha = .45) {
    const c = this.ctx;
    c.save();
    c.globalAlpha = alpha;
    c.globalCompositeOperation = "screen";
    c.drawImage(this.flameLight, x - radius, y - radius, radius * 2, radius * 2);
    c.restore();
  }
  fire(x, y, w, h) {
    const sheet = this.assets.images.flames;
    const frame = Math.floor(this.time * 10 + x * .01) % 4;
    const sw = sheet.naturalWidth / 2, sh = sheet.naturalHeight / 2;
    this.ctx.drawImage(sheet, (frame % 2) * sw, Math.floor(frame / 2) * sh,
      sw, sh, x - w / 2, y - h, w, h);
  }
  midScenery() {
    super.midScenery();
    if (!this.weight) return;
    const c = this.ctx;
    c.save();
    c.globalAlpha = this.weight;
    // Ruined boundary walls and the recessed armor crypt stay in world space.
    for (const x of [6150, 6970, 7260]) {
      if (!this.visible(x, 180)) continue;
      this.prop("balustrade", x, 640, 170, 74, .7);
      this.prop("rubble", x - 100, 644, 95, 32, .75);
    }
    if (this.visible(6380, 460)) {
      this.prop("burial-bay", 6600, 840, 420, 235, .46);
      this.light(6710, 770, 125, .18);
    }
    for (const [x, top] of [[7100, 510], [7410, 385], [7630, 265]]) {
      if (!this.visible(x, 100)) continue;
      this.prop("pillar", x, 645, 85, 645 - top, .6);
    }
    c.restore();
  }
  drawLadders() {
    if (!this.weight) { super.drawLadders(); return; }
    const c = this.ctx;
    for (const ladder of ladders) {
      if (!this.visible(ladder.x, 40) ||
        (ladder.flag && !this.game.state.flags.includes(ladder.flag)) ||
        (ladder.item && !this.game.state.inventory.includes(ladder.item))) continue;
      const chain = ladder.id.includes("chain");
      c.save();
      c.beginPath(); c.rect(ladder.x - 22, ladder.top, 44, ladder.bottom - ladder.top); c.clip();
      const top = Math.max(ladder.top, this.viewY - 120);
      const start = ladder.top + Math.floor((top - ladder.top) / 105) * 105;
      for (let y = start; y < Math.min(ladder.bottom, this.viewY + this.height + 110); y += 105)
        this.prop(chain ? "chain" : "ladder", ladder.x, y + 110, chain ? 18 : 36, 112);
      c.restore();
    }
  }
  object(o) {
    if (!this.weight || !this.texturedObject(o) || o.x < 6000) { super.object(o); return; }
    const c = this.ctx;
    if (o.type === "tower") {
      this.shadow(o.x, o.y, 180, .5);
      this.prop("tower", o.x, o.y + 6, 390, 690);
      this.prop("rubble", o.x - 155, o.y + 3, 150, 45, .85);
    } else if (o.type === "coffin") {
      this.shadow(o.x, o.y, 90, .5);
      this.prop("sarcophagus", o.x, o.y, 175, 85);
    } else if (o.type === "bell") {
      c.save(); c.translate(o.x, o.y - 145);
      const ringing = clamp(1 - (this.time - this.bellRangAt) / 7);
      c.rotate(Math.sin(this.time * 3.6) * (.012 + ringing * .28));
      this.prop("bell", 0, 145, 92, 120);
      c.restore();
    } else if (o.type === "key") {
      this.prop("pedestal", o.x, o.y, 48, 55);
      if (!this.game.state.inventory.includes("dungeon-key")) {
        const y = o.y - 81 + Math.sin(this.time * 2) * 3;
        this.light(o.x, y, 115, .65);
        c.save(); c.strokeStyle = "#ecd49a"; c.lineWidth = 2.6;
        c.shadowColor = "#e5bb70"; c.shadowBlur = 6;
        c.beginPath(); c.arc(o.x, y - 8, 6, 0, Math.PI * 2);
        c.moveTo(o.x, y - 2); c.lineTo(o.x, y + 16);
        c.lineTo(o.x + 7, y + 16); c.moveTo(o.x, y + 10); c.lineTo(o.x + 5, y + 10); c.stroke();
        c.restore();
      }
    } else if (o.type === "torch") {
      this.prop("sconce", o.x, o.y + 30, 44, 95);
      this.light(o.x + 7, o.y - 42, 185, .45 + Math.sin(this.time * 7 + o.x) * .035);
      this.fire(o.x + 7, o.y - 35, 25, 37);
    } else if (o.type === "standard") {
      c.save();
      c.strokeStyle = "#706459"; c.lineWidth = 3;
      c.beginPath(); c.moveTo(o.x, o.y); c.lineTo(o.x, o.y - 180); c.stroke();
      c.translate(o.x, o.y - 180);
      c.rotate(Math.sin(this.time * 1.1 + o.x) * .018);
      this.prop("banner", 20, 180, 64, 175);
      c.restore();
    } else if (o.type === "inscription") {
      this.shadow(o.x, o.y, 21, .4);
      this.prop("memorial", o.x, o.y, 38, 64);
    } else if (o.type === "door") {
      const open = this.game.state.flags.includes("dungeon-open");
      // The arch stays anchored; only its iron gate lifts when unlocked.
      this.prop("arch", o.x, o.y + 4, 245, 300);
      c.save();
      c.beginPath(); c.rect(o.x - 70, o.y - 230, 140, 232); c.clip();
      c.fillStyle = "#020509"; c.fillRect(o.x - 70, o.y - 230, 140, 232);
      this.prop("iron-gate", o.x, o.y - (open ? 210 : 0), 145, 235);
      c.restore();
      this.light(o.x, o.y - 120, 130, open ? .13 : .25);
      if (!open) {
        c.fillStyle = "#d3b170"; c.fillRect(o.x - 4, o.y - 119, 8, 12);
      }
    } else super.object(o);
  }
}
