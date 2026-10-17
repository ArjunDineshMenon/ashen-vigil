import { Renderer as OpeningRenderer } from "./cinematic.js";
import { ladders } from "./world.js";
import { surfaceHeight } from "./terrain.js";
import { drawUndead } from "./undead.js";

const clamp = (n, a = 0, b = 1) => Math.max(a, Math.min(b, n));
const noise = (n) => { const x = Math.sin(n * 127.1 + 311.7) * 43758.5453; return x - Math.floor(x); };

export class Renderer extends OpeningRenderer {
  enemies() { drawUndead(this); }
  constructor(canvas) {
    super(canvas);
    this.outdoorEnd = 8400;
    this.bellRangAt = -100;
  }
  prepare() {
    super.prepare();
    this.masonry = this.texturePattern("masonry");
    this.slabs = this.texturePattern("slabs");
    this.vaultLayer = document.createElement("canvas");
    this.vaultLayer.width = 2048; this.vaultLayer.height = 768;
    const v = this.vaultLayer.getContext("2d");
    v.drawImage(this.assets.images.vaults, 0, 0, 2048, 768);
    v.globalCompositeOperation = "destination-in";
    const feather = v.createLinearGradient(0, 0, 2048, 0);
    feather.addColorStop(0, "#fff0"); feather.addColorStop(.045, "#fff");
    feather.addColorStop(.955, "#fff"); feather.addColorStop(1, "#fff0");
    v.fillStyle = feather; v.fillRect(0, 0, 2048, 768);
  }
  textureWeight() { return 1; }
  texturedPlatform() { return true; }
  texturedObject() { return true; }
  sky() {
    if (!this.weight || this.cam.y < 610) super.sky();
  }
  farScenery() {
    if (!this.weight || this.cam.y < 610) super.farScenery();
  }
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
    for (const [x, y] of [[9060, 925], [9760, 1185], [10800, 1260], [11700, 1380], [12300, 1420]]) {
      if (!this.visible(x - 180, 360)) continue;
      this.prop("burial-bay", x, y, 325, 485, .42);
      this.prop("rubble", x - 120, y + 4, 120, 30, .6);
    }
    for (let x = 14380; x < 17400; x += 600) {
      if (!this.visible(x - 240, 480)) continue;
      this.prop("burial-bay", x, 1460, 440, 780, .25);
      this.prop("sarcophagus", x, 1460, 175, 75, .38);
    }
    c.restore();
  }
  cryptBackground() {
    if (!this.weight) { super.cryptBackground(); return; }
    const c = this.ctx;
    const fade = clamp((this.cam.y - 310) / 300);
    c.save(); c.globalAlpha = fade;
    c.fillStyle = "#070c12"; c.fillRect(0, 0, this.width, this.height);
    // Far vaults move slowly; the carved bays above are anchored to the world.
    const stride = 2450, width = 2600, offset = -((this.cam.x * .28) % stride);
    const y = 35 - this.cam.y * .28 + (this.height - 720) * .25;
    c.drawImage(this.vaultLayer, offset, y, width, 975);
    c.drawImage(this.vaultLayer, offset - stride, y, width, 975);
    c.drawImage(this.vaultLayer, offset + stride, y, width, 975);
    c.fillStyle = "#0b17221c"; c.fillRect(0, 0, this.width, this.height);
    c.restore();
  }
  decorateTerrain(c, p, start, w) {
    if (p.x < 8400) { super.decorateTerrain(c, p, start, w); return; }
    c.save();
    c.fillStyle = this.slabs;
    c.fillRect(p.x + start, p.y + 1, w + 2, p.oneWay ? 13 : 22);
    for (let x = 22; x < w - 20; x += 90) {
      const wx = p.x + start + x;
      const size = 24 + noise(wx) * 26;
      c.globalAlpha = .65;
      this.assets.sprite(c, "rubble", wx - size / 2,
        surfaceHeight(p, wx) - 4, size, 10 + noise(wx + 3) * 5);
    }
    c.restore();
  }
  platform(p) {
    if (p.kind === "wall" && this.weight) {
      const c = this.ctx;
      c.save(); c.fillStyle = this.masonry; c.fillRect(p.x, p.y, p.w, p.h);
      const shade = c.createLinearGradient(p.x, 0, p.x + p.w, 0);
      shade.addColorStop(0, "#03070b45"); shade.addColorStop(1, "#03070bdd");
      c.fillStyle = shade; c.fillRect(p.x, p.y, p.w, p.h); c.restore();
      return;
    }
    if (p.kind !== "bridge" || !this.weight) { super.platform(p); return; }
    const c = this.ctx;
    const from = Math.max(0, Math.floor((this.cam.x - p.x - 180) / 160));
    const to = Math.min(Math.ceil(p.w / 160), Math.ceil((this.cam.x + this.width - p.x + 180) / 160));
    c.save(); c.beginPath(); c.rect(p.x, p.y - 6, p.w, 50); c.clip();
    for (let i = from; i < to; i++) this.prop("bridge", p.x + i * 160 + 80, p.y + 38, 172, 44);
    c.strokeStyle = "#afada099"; c.lineWidth = 1;
    c.beginPath(); c.moveTo(p.x, p.y); c.lineTo(p.x + p.w, p.y); c.stroke();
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
    if (o.type === "hall") {
      // The hall's rear architecture belongs to the background passes. Keeping
      // it here would paint over the sanctuary and entrance arch when culled in.
      return;
    } else if (o.type === "great-column") {
      this.shadow(o.x, o.y, 90, .45);
      this.prop("pillar", o.x, o.y + 5, 155, o.h + 70, .88);
      this.prop("rubble", o.x + 55, o.y + 4, 115, 28, .65);
    } else if (o.type === "hanging-lantern") {
      const distance = Math.abs(this.game.player.x - o.x);
      const sway = Math.sin(this.time * 1.35 + o.x) * (.009 + clamp(1 - distance / 450) * .014);
      c.save(); c.translate(o.x, o.y - 460); c.rotate(sway);
      for (let y = 0; y < 400; y += 100) this.prop("chain", 0, y + 103, 11, 106);
      this.prop("lantern", 0, 495, 48, 100);
      this.light(0, 460, 215, .4 + Math.sin(this.time * 6 + o.x) * .025);
      this.fire(0, 475, 10, 20);
      c.restore();
    } else if (o.type === "seal") {
      const near = clamp(1 - Math.abs(this.game.player.x - o.x) / 450);
      c.save();
      const glow = c.createRadialGradient(o.x, o.y - 330, 15, o.x, o.y - 330, 520);
      glow.addColorStop(0, "#b8ced326"); glow.addColorStop(1, "#b8ced300");
      c.fillStyle = glow; c.fillRect(o.x - 520, o.y - 850, 1040, 850);
      this.shadow(o.x, o.y, 270, .5);
      this.prop("sealed-door", o.x, o.y + 3, 620, 780);
      this.light(o.x, o.y - 350, 165, .12 + near * .2);
      c.restore();
    } else if (o.type === "sanctuary") {
      this.prop("burial-bay", o.x - 30, o.y, 420, 515, .56);
      for (const x of [o.x - 265, o.x + 265]) this.prop("pillar", x, o.y, 92, 545, .75);
      this.prop("sarcophagus", o.x + 230, o.y, 145, 66, .48);
      this.light(o.x + 75, o.y - 150, 440, .7 + Math.sin(this.time * 5) * .025);
      this.prop("banner", o.x - 245, o.y - 195, 65, 215, .7);
      for (let i = 0; i < 9; i++) {
        const x = o.x - 205 + i * 52;
        const h = 11 + noise(i + 82) * 15;
        c.fillStyle = "#b7aa8a"; c.fillRect(x - 2, o.y - h, 4, h);
        this.fire(x, o.y - h + 2, 8, 15);
        if (i % 3 === 0) this.light(x, o.y - h, 75, .23);
      }
    } else if (o.type === "bones") {
      this.prop("bones", o.x, o.y + 4, o.w, 80);
    } else if (o.type === "lever") {
      const open = this.game.state.flags.includes("shortcut-open");
      this.prop("pedestal", o.x, o.y, 42, 30);
      c.save(); c.translate(o.x, o.y - 22); c.rotate(open ? .6 : -.6);
      c.strokeStyle = "#9b8d75"; c.lineWidth = 5;
      c.beginPath(); c.moveTo(0, 0); c.lineTo(0, -38); c.stroke();
      c.fillStyle = "#c5a76c"; c.beginPath(); c.arc(0, -39, 5, 0, Math.PI * 2); c.fill();
      c.restore();
      if (!open) this.light(o.x - 15, o.y - 55, 70, .3);
    } else if (o.type === "tower") {
      this.shadow(o.x, o.y, 180, .5);
      this.prop("tower", o.x, o.y + 6, 390, 690);
      this.prop("rubble", o.x - 155, o.y + 3, 150, 45, .85);
    } else if (o.type === "coffin") {
      this.shadow(o.x, o.y, 90, .5);
      this.prop("sarcophagus", o.x, o.y, 175, 85);
    } else if (o.type === "bell") {
      c.save(); c.translate(o.x, o.y - 145);
      const ringing = this.time >= this.bellRangAt ? clamp(1 - (this.time - this.bellRangAt) / 7) : 0;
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
      c.beginPath(); c.moveTo(o.x - 65, o.y);
      c.lineTo(o.x - 65, o.y - 150);
      c.quadraticCurveTo(o.x - 65, o.y - 195, o.x, o.y - 230);
      c.quadraticCurveTo(o.x + 65, o.y - 195, o.x + 65, o.y - 150);
      c.lineTo(o.x + 65, o.y); c.closePath(); c.clip();
      c.fillStyle = "#020509"; c.fillRect(o.x - 70, o.y - 230, 140, 232);
      if (open) {
        c.globalAlpha = .25;
        c.drawImage(this.assets.images.vaults, o.x - 90, o.y - 230, 260, 235);
        c.globalAlpha = 1;
      }
      this.prop("iron-gate", o.x, o.y - (open ? 210 : 0), 145, 235);
      c.restore();
      this.light(o.x, o.y - 120, 130, open ? .13 : .25);
      if (!open) {
        c.fillStyle = "#d3b170"; c.fillRect(o.x - 4, o.y - 119, 8, 12);
      }
    } else super.object(o);
  }
  atmosphere() {
    super.atmosphere();
    if (!this.weight || this.cam.x < 8100) return;
    const c = this.ctx;
    c.save();
    // Local light shafts stay tied to their fixtures rather than the screen.
    c.translate(-this.cam.x, -this.viewY);
    for (const [x, y] of [[9100, 810], [10660, 1190], [11790, 1300]]) {
      if (!this.visible(x - 100, 200)) continue;
      c.globalCompositeOperation = "screen";
      const shaft = c.createLinearGradient(x, y - 200, x + 160, y + 200);
      shaft.addColorStop(0, "#c4b18c00"); shaft.addColorStop(.4, "#c4b18c0b"); shaft.addColorStop(1, "#c4b18c00");
      c.fillStyle = shaft; c.beginPath(); c.moveTo(x - 20, y - 190);
      c.lineTo(x + 10, y - 190); c.lineTo(x + 220, y + 230); c.lineTo(x + 60, y + 230); c.fill();
    }
    c.restore();
  }
}
