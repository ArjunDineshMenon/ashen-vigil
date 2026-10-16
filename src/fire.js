const fract = n => n - Math.floor(n);
const noise = n => fract(Math.sin(n * 127.1 + 311.7) * 43758.5453);

// Photographic flame material is continuously cross-faded and advected in
// strips; different plumes have their own timing. Smoke and sparks rise in
// world space, with constant bounded counts and no per-frame image allocation.
export function drawRestingFire(r, o) {
  const c = r.ctx, t = r.time, seed = o.x * .017, low = r.quality === "low";
  const flutter = .83 + Math.sin(t * 11.7 + seed) * .065 + Math.sin(t * 19.3 + seed) * .035;
  c.save(); c.translate(o.x, o.y);
  c.globalCompositeOperation = "screen";
  c.globalAlpha = flutter * .74;
  c.drawImage(r.flameLight, -180, -174, 360, 280);
  c.globalAlpha = .38; c.drawImage(r.flameLight, -100, -24, 200, 42);
  c.globalCompositeOperation = "source-over";
  // Smoke expands, drifts and dissolves instead of looping as one flat sprite.
  for (let i = 0; i < (low ? 4 : 10); i++) {
    const age = fract(t * (.095 + noise(i + seed) * .025) + noise(i * 8 + seed));
    const w = 30 + age * 100, x = Math.sin(t * .6 - age * 3 + seed) * age * 22;
    c.globalAlpha = Math.sin(age * Math.PI) * (low ? .06 : .09);
    c.drawImage(r.fog, x - w / 2, -48 - age * 170, w, w * .75);
  }
  c.globalAlpha = 1; c.fillStyle = r.rock;
  for (let i = 0; i < 7; i++) {
    c.beginPath(); c.ellipse((i - 3) * 9, -2 + Math.sin(i * 4) * 3, 8, 5, Math.sin(i) * .4, 0, Math.PI * 2); c.fill();
    c.strokeStyle = "#8b795255"; c.lineWidth = .7; c.stroke();
  }
  // Charred crossed wood and a bed of tiny incandescent coals.
  for (let i = 0; i < 4; i++) {
    c.save(); c.translate((i - 1.5) * 9, -6); c.rotate((i % 2 ? -1 : 1) * .3);
    c.fillStyle = "#1c1918"; c.fillRect(-17, -3, 34, 6);
    c.strokeStyle = "#7b5136"; c.lineWidth = .7;
    for (let j = 0; j < 3; j++) { c.beginPath(); c.moveTo(-15 + j, j - 2); c.lineTo(14 - j * 2, j - 2); c.stroke(); }
    c.restore();
  }
  c.globalCompositeOperation = "screen";
  for (let i = 0; i < 22; i++) {
    c.globalAlpha = (.35 + noise(i) * .5) * flutter;
    c.fillStyle = i % 4 ? "#d85a19" : "#ffd38b";
    c.beginPath(); c.ellipse((noise(i * 3) - .5) * 43, -3 - noise(i + 8) * 8, 1.7, .9, 0, 0, Math.PI * 2); c.fill();
  }
  const image = r.assets.images.flames, sw = (image.naturalWidth || image.width) / 2,
    sh = (image.naturalHeight || image.height) / 2;
  for (let plume = 0; plume < (low ? 1 : 2); plume++) {
    const frame = t * (5.1 + plume * 1.13) + seed + plume * 1.7;
    const index = Math.floor(frame) % 4, blend = fract(frame);
    const height = (plume ? 42 : 61) * (1 + .055 * Math.sin(t * 8.7 + plume));
    const width = plume ? 42 : 64, strips = low ? 8 : 24;
    for (let next = 0; next < 2; next++) {
      const f = (index + next) % 4;
      c.globalAlpha = (next ? blend : 1 - blend) * (plume ? .48 : .94);
      for (let row = 0; row < strips; row++) {
        const rise = 1 - row / strips;
        const curl = Math.sin(t * 5.3 - rise * 5 + plume * 7) * rise * rise * 5;
        c.drawImage(image, (f % 2) * sw, Math.floor(f / 2) * sh + row * sh / strips,
          sw, sh / strips, -width / 2 + curl + plume * 7,
          -height + row * height / strips - 2, width, height / strips);
      }
    }
  }
  for (let i = 0; i < (low ? 7 : 18); i++) {
    const age = fract(t * (.32 + noise(i + 21) * .13) + noise(i + seed));
    const x = (noise(i) - .5) * 24 + Math.sin(age * 6 + i) * age * 17;
    c.globalAlpha = Math.sin(age * Math.PI) * .85;
    c.strokeStyle = i % 3 ? "#ed883d" : "#ffdba0"; c.lineWidth = .7 + noise(i) * .6;
    c.beginPath(); c.moveTo(x, -12 - age * 124); c.lineTo(x - age, -10 - age * 124); c.stroke();
  }
  c.globalCompositeOperation = "source-over";
  if (r.game.state.checkpoint === o.id) {
    c.globalAlpha = .85; c.fillStyle = "#d5b577"; c.font = "8px Georgia";
    c.textAlign = "center"; c.fillText("SANCTUARY", 0, -112);
  }
  c.restore();
}
