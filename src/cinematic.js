import { Renderer as LegacyRenderer } from "./renderer.js";
import { ArtAssets } from "./assets.js";
import { platforms, objects } from "./world.js";
import { surfaceHeight } from "./terrain.js";
const rand = (n) => {
  const x = Math.sin(n * 127.1 + 311.7) * 43758.5453;
  return x - Math.floor(x);
};
const clamp = (x, a = 0, b = 1) => Math.max(a, Math.min(b, x));
function canvas(w, h) {
  const c = document.createElement("canvas");
  c.width = Math.ceil(w);
  c.height = Math.ceil(h);
  return c;
}

export class Renderer extends LegacyRenderer {
  constructor(element) {
    super(element);
    this.assets = new ArtAssets();
    this.cache = new Map();
    this.forests = [];
    this.quality = "standard";
    this.samples = [];
    this.readyBuilt = false;
    this.outdoorEnd = 6200;
  }
  resize() {
    const cap = this.quality === "low" ? 1 : 1.5;
    const dpr = Math.min(devicePixelRatio || 1, cap);
    this.canvas.width = Math.round(innerWidth * dpr);
    this.canvas.height = Math.round(innerHeight * dpr);
    this.width = Math.min(
      1280,
      Math.max(900, (innerWidth / innerHeight) * 720),
    );
    this.scale = this.canvas.width / this.width;
    this.height = this.canvas.height / this.scale;
  }
  setQuality(value) {
    this.quality = value === "low" ? "low" : "standard";
    this.resize();
  }
  prepare() {
    this.cache.clear();
    this.rock = this.texturePattern("rock");
    this.earth = this.texturePattern("earth");
    this.forests = [0, 1, 2].map((layer) => {
      const c = canvas(2048, 650),
        ctx = c.getContext("2d");
      for (let i = 0; i < 18; i++) {
        const h = 230 + rand(i + layer * 23) * 330,
          w = h * (0.7 + rand(i + 10) * 0.4);
        this.assets.sprite(
          ctx,
          i % 2 ? "tree" : "tree-narrow",
          i * 125 - w / 2,
          650 - h,
          w,
          h,
        );
      }
      ctx.globalCompositeOperation = "source-in";
      ctx.fillStyle = ["#263944", "#1c303a", "#15262e"][layer];
      ctx.fillRect(0, 0, 2048, 650);
      return c;
    });
    this.silhouette = this.assets.cutout("tree");
    const fc = this.silhouette.getContext("2d");
    fc.globalCompositeOperation = "source-in";
    fc.fillStyle = "#050c12";
    fc.fillRect(0, 0, this.silhouette.width, this.silhouette.height);
    this.fog = canvas(512, 128);
    const fog = this.fog.getContext("2d");
    for (let i = 0; i < 9; i++) {
      const x = 55 + i * 50,
        y = 60 + Math.sin(i * 4) * 13,
        g = fog.createRadialGradient(x, y, 0, x, y, 65);
      g.addColorStop(0, "#b5c7cf36");
      g.addColorStop(0.5, "#9caebd14");
      g.addColorStop(1, "#9caebd00");
      fog.fillStyle = g;
      fog.fillRect(x - 65, y - 65, 130, 130);
    }
    this.flameLight = canvas(256, 256);
    const light = this.flameLight.getContext("2d");
    const g = light.createRadialGradient(128, 128, 0, 128, 128, 128);
    g.addColorStop(0, "#efb06045");
    g.addColorStop(0.35, "#dfa35b1c");
    g.addColorStop(1, "#dfa35b00");
    light.fillStyle = g;
    light.fillRect(0, 0, 256, 256);
    this.readyBuilt = true;
  }
  texturePattern(id) {
    const part = this.assets.cutout(id),
      patch = canvas(256, 256),
      p = patch.getContext("2d");
    p.drawImage(part, 0, 0, 256, 256);
    p.globalCompositeOperation = "destination-in";
    const mask = p.createRadialGradient(128, 128, 65, 128, 128, 128);
    mask.addColorStop(0, "#fff");
    mask.addColorStop(1, "#fff0");
    p.fillStyle = mask;
    p.fillRect(0, 0, 256, 256);
    const tile = canvas(512, 512),
      c = tile.getContext("2d");
    c.fillStyle = id === "rock" ? "#21272a" : "#25251f";
    c.fillRect(0, 0, 512, 512);
    // Wrapped feathered patches remove hard seams without mirrored rock shapes.
    for (let row = 0; row < 4; row++)
      for (let col = 0; col < 4; col++) {
        const seed = row * 4 + col + (id === "rock" ? 0 : 50),
          x = col * 128 + rand(seed) * 50,
          y = row * 128 + rand(seed + 21) * 50,
          size = 240 + rand(seed + 3) * 60,
          angle = rand(seed + 71) * Math.PI * 2;
        for (const dx of [-512, 0, 512])
          for (const dy of [-512, 0, 512]) {
            c.save();
            c.translate(x + dx, y + dy);
            c.rotate(angle);
            c.drawImage(patch, -size / 2, -size / 2, size, size);
            c.restore();
          }
      }
    return this.ctx.createPattern(tile, "repeat");
  }
  draw(game, options) {
    const begin = performance.now();
    if (this.assets.ready && !this.readyBuilt) this.prepare();
    this.weight = this.readyBuilt ? this.textureWeight(game) : 0;
    game.particleLimit = this.quality === "low" ? 45 : 120;
    super.draw(game, options);
    this.samples.push(performance.now() - begin);
    if (this.samples.length > 300) this.samples.shift();
  }
  textureWeight(game) { return clamp((6200 - game.camera.x) / 650); }
  texturedPlatform(p) { return p.x < 6380; }
  texturedObject(o) { return o.x < 6000; }
  sky() {
    if (this.weight < 1) super.sky();
    if (!this.weight) return;
    const c = this.ctx;
    c.save();
    c.globalAlpha = this.weight;
    const w = 1900,
      h = 950,
      x = -this.cam.x * 0.025,
      y = -165 - this.cam.y * 0.1 + (this.height - 720) * 0.3;
    c.drawImage(this.assets.images.sky, x, y, w, h);
    if (x + w < this.width) c.drawImage(this.assets.images.sky, x + w, y, w, h);
    c.fillStyle = "#07101c42";
    c.fillRect(0, 0, this.width, this.height);
    c.restore();
  }
  farScenery() {
    if (this.weight < 1) super.farScenery();
    if (!this.weight) return;
    const c = this.ctx;
    c.save();
    for (let i = 0; i < 3; i++) {
      const factor = [0.12, 0.28, 0.46][i],
        w = 2048,
        offset = -((this.cam.x * factor) % w);
      const base =
        600 - this.cam.y * (0.15 + i * 0.15) + (this.height - 720) * 0.5;
      c.globalAlpha = this.weight * [0.42, 0.6, 0.8][i];
      c.drawImage(this.forests[i], offset - 200, base - 650, w, 650);
      c.drawImage(this.forests[i], offset - 200 + w, base - 650, w, 650);
      const mist = c.createLinearGradient(0, base - 180, 0, base + 40);
      mist.addColorStop(0, "#8095a600");
      mist.addColorStop(0.65, "#8095a624");
      mist.addColorStop(1, "#8095a600");
      c.fillStyle = mist;
      c.fillRect(0, base - 180, this.width, 220);
    }
    c.restore();
  }
  floorAt(x) {
    return platforms
      .filter((p) => !p.oneWay && p.y < 1000 && x >= p.x && x <= p.x + p.w)
      .sort((a, b) => a.y - b.y)[0];
  }
  midScenery() {
    if (!this.weight) {
      super.midScenery();
      return;
    }
    const c = this.ctx;
    if (this.weight < 1) {
      c.save();
      c.globalAlpha = 1 - this.weight;
      super.midScenery();
      c.restore();
    }
    c.save();
    c.globalAlpha = this.weight;
    const start = Math.floor((this.cam.x - 500) / 400);
    for (let i = start; i < start + 6; i++) {
      const x = i * 400 + rand(i + 81) * 170,
        ground = this.floorAt(x);
      if (!ground || x > this.outdoorEnd) continue;
      const y = surfaceHeight(ground, x),
        h = 330 + rand(i + 51) * 200;
      c.globalAlpha = this.weight * 0.78;
      this.assets.sprite(
        c,
        i % 2 ? "tree" : "tree-narrow",
        x - h * 0.45,
        y - h,
        h * 0.9,
        h,
      );
    }
    c.globalAlpha = this.weight * 0.8;
    const graveStart = Math.floor(this.cam.x / 100) - 2;
    for (let i = graveStart; i < graveStart + 18; i++) {
      const x = i * 100 + rand(i + 4) * 45,
        p = this.floorAt(x);
      if (!p || x > this.outdoorEnd - 100) continue;
      const h = 28 + rand(i + 39) * 42,
        y = surfaceHeight(p, x);
      this.assets.sprite(
        c,
        i % 4 ? "grave" : "cross",
        x - h * 0.36,
        y - h,
        h * 0.72,
        h,
      );
    }
    c.globalCompositeOperation = "screen";
    c.globalAlpha = this.weight * 0.45;
    for (let i = 0; i < 3; i++) {
      const x =
        this.cam.x - 400 + i * 560 + Math.sin(this.time * 0.06 + i) * 100;
      c.drawImage(this.fog, x, 455 + Math.sin(i * 3) * 45, 950, 150);
    }
    c.restore();
  }
  terrainChunk(p, index) {
    const key = `${p.id}:${index}`;
    if (this.cache.has(key)) {
      const hit = this.cache.get(key);
      this.cache.delete(key);
      this.cache.set(key, hit);
      return hit;
    }
    const start = index * 512,
      w = Math.min(512, p.w - start),
      top =
        Math.min(p.y, ...(p.surface || [[0, 0]]).map((pt) => p.y + pt[1])) - 28;
    const depth = p.oneWay ? Math.max(p.h + 35, 65) : 420;
    const image = canvas(w + 2, depth + 80),
      c = image.getContext("2d");
    c.translate(-p.x - start, -top);
    c.save();
    c.beginPath();
    for (let x = 0; x <= w; x += 8) {
      const wx = p.x + start + x,
        y = surfaceHeight(p, wx);
      if (!x) c.moveTo(wx, y);
      else c.lineTo(wx, y);
    }
    c.lineTo(p.x + start + w, surfaceHeight(p, p.x + start + w));
    if (p.oneWay) {
      for (let x = w; x >= 0; x -= 12)
        c.lineTo(p.x + start + x, p.y + depth - 20 - rand(p.x + x) * 22);
    } else {
      c.lineTo(p.x + start + w, top + image.height);
      c.lineTo(p.x + start, top + image.height);
    }
    c.closePath();
    c.clip();
    c.fillStyle = p.kind === "earth" ? this.earth : (p.x >= 8400 ? this.masonry || this.rock : this.rock);
    c.fillRect(p.x + start, top, w + 2, image.height);
    if (p.kind === "earth") {
      c.globalAlpha = 0.72;
      c.fillStyle = this.rock;
      c.fillRect(p.x + start, p.y + 45, w + 2, 240);
      c.globalAlpha = 1;
    }
    const shade = c.createLinearGradient(0, p.y - 5, 0, p.y + depth);
    shade.addColorStop(0, "#0c151d00");
    shade.addColorStop(0.2, "#0b12194a");
    shade.addColorStop(1, p.oneWay ? "#06101980" : "#070e16ff");
    c.fillStyle = shade;
    c.fillRect(p.x + start, top, w + 2, image.height);
    c.restore();
    c.strokeStyle = "#a1ac8b8c";
    c.lineWidth = 1.5;
    c.beginPath();
    for (let x = 0; x <= w; x += 8) {
      const wx = p.x + start + x,
        y = surfaceHeight(p, wx);
      if (!x) c.moveTo(wx, y);
      else c.lineTo(wx, y);
    }
    c.stroke();
    this.decorateTerrain(c, p, start, w);
    c.globalAlpha = 1;
    const result = { image, x: p.x + start, y: top };
    this.cache.set(key, result);
    if (this.cache.size > 36) {
      const oldest = this.cache.keys().next().value;
      const old = this.cache.get(oldest);
      old.image.width = 0;
      this.cache.delete(oldest);
    }
    return result;
  }
  decorateTerrain(c, p, start, w) {
    for (let x = 18; x < w; x += 65) {
      const wx = p.x + start + x,
        y = surfaceHeight(p, wx),
        h = 18 + rand(wx) * 16;
      c.globalAlpha = 0.7;
      this.assets.sprite(c, "grass", wx - 22, y - h + 2, 45, h);
    }
    for (let x = 22; x < w; x += 140) {
      const wx = p.x + start + x,
        y = surfaceHeight(p, wx);
      c.globalAlpha = 0.6;
      this.assets.sprite(c, "roots", wx - 40, y + 4, 95, p.oneWay ? 55 : 95);
    }
  }
  platform(p) {
    if (!this.weight || !this.texturedPlatform(p)) {
      super.platform(p);
      return;
    }
    const c = this.ctx;
    c.save();
    if (this.weight < 1) {
      super.platform(p);
      c.globalAlpha = this.weight;
    }
    if (!p.oneWay) {
      c.fillStyle = "#070e16";
      c.fillRect(p.x, p.y + 220, p.w, Math.max(0, p.h - 220));
    }
    const first = Math.max(0, Math.floor((this.cam.x - p.x - 40) / 512)),
      last = Math.min(
        Math.ceil(p.w / 512),
        Math.ceil((this.cam.x + this.width + 40 - p.x) / 512),
      );
    for (let i = first; i < last; i++) {
      const chunk = this.terrainChunk(p, i);
      c.drawImage(chunk.image, chunk.x, chunk.y);
    }
    c.restore();
  }
  object(o) {
    if (!this.weight || !this.texturedObject(o)) {
      super.object(o);
      return;
    }
    const c = this.ctx,
      a = this.assets;
    if (this.weight < 1) {
      c.save();
      c.globalAlpha = 1 - this.weight;
      super.object(o);
      c.restore();
    }
    if (o.type === "flame") {
      c.save();
      c.translate(o.x, o.y);
      c.globalAlpha = this.weight;
      c.globalCompositeOperation = "screen";
      c.drawImage(this.flameLight, -160, -175, 320, 260);
      c.globalCompositeOperation = "source-over";
      c.fillStyle = this.rock;
      for (let i = 0; i < 6; i++) {
        c.beginPath();
        c.ellipse((i - 2.5) * 10, -3, 10, 5, Math.sin(i) * 0.5, 0, Math.PI * 2);
        c.fill();
      }
      const fire = this.assets.images.flames,
        frame = Math.floor(this.time * 10) % 4,
        w = fire.naturalWidth / 2,
        h = fire.naturalHeight / 2;
      c.drawImage(
        fire,
        (frame % 2) * w,
        Math.floor(frame / 2) * h,
        w,
        h,
        -48,
        -90,
        96,
        92,
      );
      for (let i = 0; i < 8; i++) {
        const f = (this.time * 0.3 + rand(i)) % 1;
        c.globalAlpha = (1 - f) * this.weight;
        c.fillStyle = "#f6c186";
        c.fillRect(Math.sin(i * 21 + this.time) * 22 * f, -25 - f * 105, 1, 2);
      }
      if (this.game.state.checkpoint === o.id) {
        c.globalAlpha = this.weight;
        c.fillStyle = "#d5b577";
        c.font = "8px Inter,Arial";
        c.textAlign = "center";
        c.fillText("SANCTUARY", 0, -112);
      }
      c.restore();
      return;
    }
    if (o.type === "corpse") {
      c.save();
      c.translate(o.x, o.y - 7);
      c.rotate(-Math.PI / 2);
      a.sprite(c, "torso", -15, -20, 34, 40);
      a.sprite(c, "head", -10, -35, 22, 23);
      a.sprite(c, "leg", -6, 13, 14, 28);
      a.sprite(c, "arm", 10, -15, 9, 25);
      c.restore();
      const fright = clamp(1 - Math.abs(this.game.player.x - o.x) / 300);
      c.save();
      c.strokeStyle = "#061018";
      c.lineWidth = 2;
      for (let i = 0; i < 3; i++) {
        const x = o.x + 10 + i * 22 + Math.sin(i + this.time) * fright * 65,
          y = o.y - 20 - fright * 100 - i * 10,
          wing = Math.sin(this.time * 10 + i) * 7;
        c.beginPath();
        c.moveTo(x - 10, y - wing);
        c.lineTo(x, y);
        c.lineTo(x + 10, y - wing);
        c.stroke();
      }
      c.restore();
      return;
    }
    c.save();
    c.globalAlpha = this.weight;
    const types = {
      coffin: ["coffin", 150, 85],
      statue: ["statue", (o.h || 180) * 0.62, o.h || 180],
      arch: ["arch", (o.w || 160) + 70, o.h || 280],
      inscription: ["grave", 36, 55],
      chest: ["chest", 60, 42],
      column: ["cross", 50, o.h || 110],
    };
    if (types[o.type]) {
      const [sprite, w, h] = types[o.type];
      this.shadow(o.x, o.y, w * 0.45, 0.35);
      if (o.type === "chest" && this.game.state.opened.includes(o.id)) {
        // Keep the wooden body, then draw a separately hinged textured lid.
        const r = a.rects.chest;
        c.drawImage(
          a.images.atlas,
          r[0],
          r[1] + r[3] * 0.42,
          r[2],
          r[3] * 0.58,
          o.x - w / 2,
          o.y - h * 0.58,
          w,
          h * 0.58,
        );
        c.save();
        c.translate(o.x - w / 2, o.y - h * 0.58);
        c.rotate(-0.9);
        c.drawImage(
          a.images.atlas,
          r[0],
          r[1],
          r[2],
          r[3] * 0.42,
          0,
          -h * 0.42,
          w,
          h * 0.42,
        );
        c.restore();
      } else a.sprite(c, sprite, o.x - w / 2, o.y - h, w, h);
      if (o.type === "chest" && !this.game.state.opened.includes(o.id)) {
        c.globalAlpha = 0.7 + Math.sin(this.time * 2) * 0.15;
        c.drawImage(this.flameLight, o.x - 55, o.y - 65, 110, 90);
      }
      if (o.type === "inscription") {
        c.fillStyle = "#b4ac8580";
        c.fillRect(o.x - 8, o.y - 35, 16, 1);
        c.fillRect(o.x - 8, o.y - 30, 14, 1);
      }
    } else {
      c.restore();
      super.object(o);
      if (o.type === "flame") {
        c.save();
        c.globalAlpha = this.weight * (0.7 + Math.sin(this.time * 7) * 0.04);
        c.globalCompositeOperation = "screen";
        c.drawImage(this.flameLight, o.x - 150, o.y - 185, 300, 280);
        c.restore();
      }
      return;
    }
    c.restore();
  }
  shadow(x, y, w, alpha = 0.3) {
    const c = this.ctx;
    c.save();
    c.globalAlpha = alpha;
    c.fillStyle = "#020609";
    c.beginPath();
    c.ellipse(x, y + 1, w, Math.max(2, w * 0.11), 0, 0, Math.PI * 2);
    c.fill();
    c.restore();
  }
  player(p) {
    if (!this.weight) {
      super.player(p);
      return;
    }
    const c = this.ctx,
      a = this.assets,
      feet = p.y + p.h;
    if (this.weight < 1) {
      c.save();
      c.globalAlpha = 1 - this.weight;
      super.player(p);
      c.restore();
    }
    this.shadow(p.x + p.w / 2, feet, 21, p.grounded ? 0.55 : 0.18);
    c.save();
    c.translate(p.x + p.w / 2, feet);
    c.scale(p.facing, 1);
    c.globalAlpha = this.weight;
    c.shadowColor = "#b3c7d4";
    c.shadowBlur = 1.2;
    if (p.invulnerable > 0 && Math.floor(this.time * 20) % 2)
      c.globalAlpha *= 0.4;
    const moving = Math.abs(p.vx) > 20 && p.grounded,
      stride = moving
        ? Math.sin(this.time * (Math.abs(p.vx) > 350 ? 17 : 13)) * 0.5
        : 0;
    if (p.dash > 0) {
      c.globalAlpha = 0.17 * this.weight;
      for (let i = 1; i < 4; i++)
        a.sprite(c, "torso", -18 - i * 14, -46, 32, 35);
      c.globalAlpha = this.weight;
    }
    const leg = (x, angle) => {
      c.save();
      c.translate(x, -22);
      c.rotate(angle);
      a.sprite(c, "leg", -4, 0, 12, 24);
      c.restore();
    };
    leg(-5, -stride + (p.grounded ? 0 : 0.3));
    leg(5, stride - (p.grounded ? 0 : 0.6));
    c.save();
    c.translate(-2, -43);
    c.rotate(p.dash > 0 ? 0.25 : Math.sin(this.time * 2) * 0.015);
    a.sprite(c, "torso", -18, -1, 34, 31);
    c.restore();
    a.sprite(c, "head", -11, -62, 23, 23);
    c.save();
    c.translate(8, -41);
    c.rotate(-stride * 0.35 + (p.climbing ? -1.6 : 0));
    a.sprite(c, "arm", -3, 0, 9, 25);
    c.restore();
    if (this.game.state.equipped.armor) {
      c.fillStyle = "#b4b8a044";
      c.fillRect(6, -42, 8, 5);
    }
    if (this.game.state.equipped.sword) {
      c.strokeStyle =
        this.game.state.equipped.sword === "pilgrim-sword"
          ? "#d2d7be"
          : "#9e9b89";
      c.lineWidth = 2;
      c.beginPath();
      c.moveTo(10, -17);
      c.lineTo(26, -2);
      c.stroke();
      c.strokeStyle = "#9f8958";
      c.beginPath();
      c.moveTo(8, -12);
      c.lineTo(16, -20);
      c.stroke();
    }
    c.restore();
  }
  atmosphere() {
    if (!this.weight) {
      super.atmosphere();
      return;
    }
    const c = this.ctx;
    c.save();
    const count = this.quality === "low" ? 3 : 7;
    for (let i = 0; i < count; i++) {
      const factor = 0.25 + (i % 3) * 0.3,
        w = 520 + rand(i) * 380;
      const x =
        ((((i * 317 +
          Math.sin(this.time * 0.04 + i) * 90 -
          this.cam.x * factor) %
          (this.width + w)) +
          this.width +
          w) %
          (this.width + w)) -
        w;
      const y =
        this.height * 0.57 +
        Math.sin(i * 3 + this.time * 0.09) * 55 +
        (i % 3) * 42;
      c.globalAlpha = this.weight * (i % 2 ? 0.5 : 0.65);
      c.globalCompositeOperation = "screen";
      c.drawImage(this.fog, x, y, w, 75 + rand(i + 4) * 65);
    }
    c.globalCompositeOperation = "source-over";
    c.globalAlpha = this.weight * 0.75;
    for (let i = 0; i < (this.quality === "low" ? 14 : 36); i++) {
      const x =
          (rand(i) * this.width -
            this.time * (2 + rand(i + 7) * 4) -
            this.cam.x * 0.3) %
          this.width,
        y = (rand(i + 21) * this.height + this.time * 2) % this.height;
      c.fillStyle = i % 9 === 0 ? "#d8bd83" : "#b1bfbb";
      c.fillRect(x < 0 ? x + this.width : x, y, 1, 1);
    }
    // Foreground roots and grass scroll faster; they stay below the foot line.
    c.save();
    c.translate(-this.cam.x * 1.08, -this.viewY);
    for (const x of [-260, 1900, 3550, 5900]) {
      const screen = x - this.cam.x * 1.08;
      if (screen + 420 < 0 || screen > this.width) continue;
      const ground = this.floorAt(Math.max(0, x));
      if (!ground) continue;
      c.globalAlpha = 0.38 * this.weight;
      c.drawImage(
        this.silhouette,
        x,
        surfaceHeight(ground, Math.max(0, x)) - 280,
        420,
        620,
      );
    }
    const start = Math.floor((this.cam.x * 1.08) / 170) - 1;
    for (let i = start; i < start + 10; i++) {
      const x = i * 170,
        p = this.floorAt(x);
      if (!p || x > this.outdoorEnd) continue;
      const y = surfaceHeight(p, x) + 65;
      c.globalAlpha = 0.8 * this.weight;
      aSprite(this.assets, c, "grass", x - 45, y - 45, 110, 65);
    }
    c.restore();
    c.restore();
  }
  metrics() {
    const sorted = [...this.samples].sort((a, b) => a - b);
    return {
      quality: this.quality,
      drawMsMean: sorted.reduce((a, b) => a + b, 0) / (sorted.length || 1),
      drawMsP95: sorted[Math.floor(sorted.length * 0.95)] || 0,
      terrainChunks: this.cache.size,
      pixelRatio: (this.scale * this.width) / innerWidth,
    };
  }
}
function aSprite(a, c, id, x, y, w, h) {
  a.sprite(c, id, x, y, w, h);
}
