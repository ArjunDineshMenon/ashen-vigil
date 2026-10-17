import { Game, freshState, restoreState, SAVE_KEY } from "./engine.js";
import { WORLD, regions, objects, items, objectiveFor } from "./world.js";
import { Renderer } from "./depths.js";
import { enterOpening, checkpointName } from "./entry.js";
const $ = (id) => document.getElementById(id);
let saved = null;
try {
  saved = JSON.parse(localStorage.getItem(SAVE_KEY));
} catch {}
const game = new Game(restoreState(saved));
const renderer = new Renderer($("scene"));
try {
  renderer.setQuality(localStorage.getItem("ashen-vigil-graphics-v1"));
} catch {}
let loadingArtwork = false,
  artworkFailed = false;
const frameTimes = [];
let started = false,
  modal = null,
  selection = 0,
  sound = false,
  last = performance.now(),
  saveWarning = false;
const held = new Set(),
  pressed = new Set(),
  released = new Set();
let toastTimer, bannerTimer, audioContext, ambientGain;
let nextAmbience = 0;
function titleEntry() {
  const hasProgress = !!game.state.checkpoint || game.state.visited.length > 0;
  $("continue-button").hidden = !hasProgress;
  $("checkpoint-name").textContent = checkpointName(game.state);
  $("entry-note").textContent = hasProgress
    ? "Enter at the opening with your relics intact. Your resting flame is kept."
    : "Follow the flame. Descend into the forgotten.";
}
titleEntry();
function start(destination = "opening") {
  if (!renderer.assets.ready) {
    if (artworkFailed) loadArtwork();
    return;
  }
  if (destination === "opening") enterOpening(game);
  else if (destination === "checkpoint") {
    // Returning from the title always honors the labelled saved flame.
    const checkpoint = new Game(game.state);
    game.player = checkpoint.player;
    game.camera = checkpoint.camera;
    game.region = null;
    game.near = null;
  }
  started = true;
  held.clear();
  pressed.clear();
  released.clear();
  game.pendingInput = {}; game.accumulator = 0;
  $("title-screen").hidden = true;
  for (const id of ["hud", "objective", "bottom-hud"]) $(id).hidden = false;
  $("scene").focus();
  showArea(regions.find((r) => r.name === (destination === "checkpoint" ? checkpointName(game.state) : regions[0].name)) || regions[0]);
  updateUI();
}
async function loadArtwork() {
  if (loadingArtwork) return;
  loadingArtwork = true;
  artworkFailed = false;
  $("start-button").disabled = true;
  $("continue-button").disabled = true;
  $("loading-state").hidden = false;
  $("loading-label").textContent = "Preparing the graveyard · 0%";
  $("loading-progress").value = 0;
  $("loading-progress").hidden = false;
  try {
    await renderer.assets.load((progress) => {
      $("loading-progress").value = progress;
      $("loading-label").textContent =
        `Preparing the graveyard · ${Math.round(progress * 100)}%`;
    });
    renderer.prepare();
    $("loading-state").hidden = true;
    $("start-button").innerHTML = '<span>Enter the graveyard<small>The Unmarked Tomb</small></span><kbd>↵</kbd>';
  } catch {
    artworkFailed = true;
    $("loading-label").textContent =
      "The artwork could not be loaded. Check your connection and retry.";
    $("loading-progress").hidden = true;
    $("start-button").innerHTML = '<span>Retry artwork<small>Return to the graveyard</small></span><kbd>↵</kbd>';
  } finally {
    loadingArtwork = false;
    $("start-button").disabled = false;
    $("continue-button").disabled = artworkFailed;
  }
}
function save() {
  try {
    localStorage.setItem(SAVE_KEY, JSON.stringify(game.state));
    $("save-state").textContent = "PROGRESS SAVED";
  } catch {
    if (!saveWarning) {
      toast("Local saving is unavailable in this browser.");
      saveWarning = true;
    }
    $("save-state").textContent = "SAVING UNAVAILABLE";
  }
}
function toast(text, duration=4200) {
  $("toast").textContent = text;
  $("toast").classList.add("visible");
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => $("toast").classList.remove("visible"), duration);
}
function showArea(region) {
  $("area-number").textContent = `THE FORSAKEN GRAVEYARD · ${region.numeral}`;
  $("area-name").textContent = region.name;
  $("area-banner").classList.add("visible");
  clearTimeout(bannerTimer);
  bannerTimer = setTimeout(
    () => $("area-banner").classList.remove("visible"),
    3800,
  );
}
function showModal(
  type,
  title,
  eyebrow,
  body,
  actions = "<button data-close>Return <kbd>Esc</kbd></button>",
) {
  const panel = $("modal").querySelector(".modal-content");
  const previousScroll = modal === type ? panel.scrollTop : 0;
  modal = type;
  $("modal").dataset.screen = type;
  held.clear();
  pressed.clear();
  released.clear();
  game.pendingInput = {}; game.accumulator = 0;
  $("modal-title").textContent = title;
  $("modal-eyebrow").textContent = eyebrow;
  $("modal-body").innerHTML = body;
  $("modal-actions").innerHTML = actions;
  $("modal").hidden = false;
  const first =
    $("modal").querySelector("button.selected") ||
    $("modal").querySelector("button");
  first?.focus({ preventScroll: true });
  panel.scrollTop = previousScroll;
  $("modal").querySelector("button.selected")?.scrollIntoView({ block: "nearest" });
}
function closeModal() {
  modal = null;
  $("modal").hidden = true;
  held.clear();
  pressed.clear();
  released.clear();
  game.pendingInput = {}; game.accumulator = 0;
  (started ? $("scene") : $("start-button")).focus();
}
function inventory() {
  selection = 0;
  renderInventory();
}
function artwork(id) {
  const rect = renderer.assets.rects[id];
  if (!rect) return "";
  return `<svg viewBox="${rect.join(" ")}" aria-hidden="true"><image href="assets/graveyard/atlas.webp" width="1254" height="1254"/></svg>`;
}
function relicIcon(type) {
  const paths = {
    sword: '<path d="m10 38 5-5m0-8 11 11m-8-8L38 8l-3 13-13 13M8 40l5-1-4-4Z"/>',
    armor: '<path d="m17 9-9 6 4 12 5-3-2 17h22l-2-17 5 3 4-12-9-6c0 9-18 9-18 0ZM26 22v14"/>',
    key: '<circle cx="18" cy="16" r="9"/><path d="m24 23 16 17m-5-5 5-5m-10 0 5-5"/>',
    supply: '<path d="M20 7h12v7l-3 4c14 16 12 24-3 24S9 34 23 18l-3-4ZM17 29h18M20 7V4h12v3"/>',
  };
  return `<svg class="relic-symbol" viewBox="0 0 52 48" aria-hidden="true">${paths[type] || paths.supply}</svg>`;
}
function renderInventory() {
  const list = game.state.inventory.map((id) => ({ id, ...items[id] }));
  const body = list.length
    ? `<div class="inventory-summary"><span>${list.length} relics carried</span><span>${game.state.heals} healing draughts</span></div><div class="item-grid">${list.map((it, i) => `<button class="item-row ${i === selection ? "selected" : ""}" data-equip="${it.id}"><span class="item-illustration">${relicIcon(it.type)}</span><span class="item-description">${game.state.equipped[it.slot] === it.id ? '<span class="equipped">EQUIPPED</span>' : ""}<span class="item-name">${it.name}</span><small>${it.description}</small></span></button>`).join("")}</div>`
    : '<p>You carry only the weight of waking.</p><p class="note">Search the graveyard for chests and forgotten relics.</p>';
  showModal(
    "inventory",
    "Relics of the forgotten",
    "INVENTORY",
    body +
      `<p class="note">Healing draughts: ${game.state.heals} · Kneel at a resting flame to recover.<br>Equip a sword and press J to swing. Press J again during the cut for a return stroke. The dead now stalk the road. Watch their wind-up; dodge just as a strike reaches you to weave through that single attack.</p>`,
    "<span><kbd>↑</kbd><kbd>↓</kbd> Select</span><span><kbd>↵</kbd> Equip</span><button data-close>Return <kbd>I</kbd> / <kbd>Esc</kbd></button>",
  );
}
function map() {
  showModal(
    "map",
    "The Forsaken Graveyard",
    "REGION I · YOUR PILGRIMAGE",
    `<svg class="region-map" viewBox="0 0 720 120" role="img" aria-label="The journey moves east through the graveyard and descends into the ossuary"><path d="M20 30H325L365 12H405L365 35H425L475 85H545L585 98H700" fill="none" stroke="#6f806a" stroke-width="2" stroke-dasharray="4 4"/>${regions
      .map((r, i) => {
        const points = [
          [25, 30],
          [120, 30],
          [235, 30],
          [330, 30],
          [388, 12],
          [495, 85],
          [585, 98],
          [675, 98],
        ];
        const [x, y] = points[i] || [0, 0];
        return `<circle cx="${x}" cy="${y}" r="${r.id === game.region?.id ? 6 : 3}" fill="${game.state.visited.includes(r.id) ? "#c3ab78" : "#34413b"}"/><text x="${x}" y="${y + 20}" text-anchor="middle" fill="#829681" font-size="9">${r.numeral}</text>`;
      })
      .join(
        "",
      )}</svg><div class="map-list">${regions.map((r) => `<div class="map-location ${r.id === game.region?.id ? "current" : ""}">${r.numeral}. ${game.state.visited.includes(r.id) ? r.name : "Unexplored"}<small>${game.state.visited.includes(r.id) ? r.description : "The dark keeps its secrets."}</small></div>`).join("")}</div><p class="note">${game.state.opened.length} chests opened · ${game.state.visited.length} / ${regions.length} places discovered<br>Your flame is your checkpoint. Explore on foot; there is no fast travel.</p>`,
    "<button data-close>Return <kbd>M</kbd> / <kbd>Esc</kbd></button>",
  );
}
function pause() {
  selection = 0;
  renderPause();
}
function renderPause() {
  showModal(
    "pause",
    "A moment in the dark",
    "PAUSED",
    `<div class="pause-layout"><div class="pause-options">${[
      ["resume", "Continue your vigil", "Return to the path"],
      ["opening", "Revisit the Unmarked Tomb", "Explore the renewed opening · keep your progress"],
      ["checkpoint", "Return to the resting flame", checkpointName(game.state)],
      ["settings", "Through the mist", `Graphics · ${renderer.quality === "low" ? "Low" : "Standard"}`],
      ["title", "Leave the path", "Return to the title screen"],
      ["reset", "Begin a new pilgrimage", "Start over · erases this vigil"],
    ].map(([action, label, detail], i) => `<button class="${selection === i ? "selected" : ""}" data-${action}><span>${label}<small>${detail}</small></span><span class="menu-mark" aria-hidden="true">${String(i + 1).padStart(2, "0")}</span></button>`).join("")}</div><aside class="pause-aside"><div class="eyebrow">THE TRAVELER’S GUIDE</div><p>The flame remembers<br>where you rest.</p><div class="control-list"><span><kbd>A</kbd> <kbd>D</kbd> Move</span><span><kbd>Shift</kbd> Sprint</span><span><kbd>Space</kbd> Jump twice</span><span><kbd>K</kbd> / <kbd>L</kbd> Dodge</span><span><kbd>W</kbd> <kbd>S</kbd> Climb</span><span><kbd>S</kbd> + <kbd>Space</kbd> Drop</span><span><kbd>E</kbd> Interact</span><span><kbd>J</kbd> Sword / combo</span><span><kbd>Q</kbd> Heal</span><span><kbd>I</kbd> Relics</span><span><kbd>M</kbd> Map</span><span><kbd>O</kbd> Sound</span></div><p class="note">Progress saves at interactions and discoveries. Falls return you to your flame.</p><p class="note">K / L rolls; in the air it dashes. A precisely timed roll weaves through one incoming attack for a split second. J swings your sword; press again during the cut for a return stroke.</p></aside></div>`,
    "<span><kbd>↑</kbd><kbd>↓</kbd> Select</span><span><kbd>↵</kbd> Confirm</span><button data-close>Return <kbd>Esc</kbd></button>",
  );
}
function confirmReset() {
  showModal(
    "reset",
    "Let this vigil end?",
    "NEW PILGRIMAGE",
    "<p>Your collected relics, opened chests and checkpoints will be erased.</p>",
    "<button data-new>Start anew <kbd>↵</kbd></button><button data-close>Keep this vigil <kbd>Esc</kbd></button>",
  );
}
function newGame() {
  Object.assign(game, new Game(freshState()));
  save();
  closeModal();
  showArea(regions[0]);
}
function selectPause() {
  $("modal-body").querySelectorAll(".pause-options button")[selection]?.click();
}
function title() {
  closeModal();
  started = false;
  for (const id of ["hud", "objective", "bottom-hud", "tutorial", "interaction"]) $(id).hidden = true;
  $("area-banner").classList.remove("visible");
  $("toast").classList.remove("visible");
  titleEntry();
  $("title-screen").hidden = false;
  $("start-button").focus();
}
function graphics() {
  selection = renderer.quality === "low" ? 1 : 0;
  renderGraphics();
}
function renderGraphics() {
  showModal(
    "graphics",
    "Through the mist",
    "GRAPHICS",
    `<p class="screen-intro">Choose how the graveyard reveals itself.</p><div class="pause-options quality-options"><button class="${selection === 0 ? "selected" : ""}" data-quality="standard"><span>Standard <small>Layered mist · ember trails · full moonlight</small></span><span class="menu-mark" aria-hidden="true">I</span></button><button class="${selection === 1 ? "selected" : ""}" data-quality="low"><span>Low <small>Lighter fog · fewer embers · lower resolution</small></span><span class="menu-mark" aria-hidden="true">II</span></button></div><p class="note">Terrain detail and gameplay remain the same in both modes.<br>Your choice is remembered on this device.</p>`,
    "<span><kbd>↑</kbd><kbd>↓</kbd> Select</span><span><kbd>↵</kbd> Apply</span><button data-close>Return <kbd>Esc</kbd></button>",
  );
}
function applyQuality(value) {
  renderer.setQuality(value);
  try {
    localStorage.setItem("ashen-vigil-graphics-v1", renderer.quality);
  } catch {}
  closeModal();
  toast(`Graphics · ${renderer.quality === "low" ? "Low" : "Standard"}`);
}
function toggleSound() {
  sound = !sound;
  if (sound) {
    audioContext ??= new (window.AudioContext || window.webkitAudioContext)();
    audioContext.resume();
    if (!ambientGain) {
      // Original synthesized wind: generated locally, with no audio downloads.
      const buffer = audioContext.createBuffer(
        1,
        audioContext.sampleRate * 4,
        audioContext.sampleRate,
      );
      const data = buffer.getChannelData(0);
      for (let i = 0; i < data.length; i++)
        data[i] = (Math.random() * 2 - 1) * 0.5;
      const source = audioContext.createBufferSource();
      source.buffer = buffer;
      source.loop = true;
      const filter = audioContext.createBiquadFilter();
      filter.type = "lowpass";
      filter.frequency.value = 230;
      ambientGain = audioContext.createGain();
      ambientGain.gain.value = 0;
      source.connect(filter);
      filter.connect(ambientGain);
      ambientGain.connect(audioContext.destination);
      source.start();
    }
    tone(90, 0.15, 0.04);
  }
  if (ambientGain)
    ambientGain.gain.setTargetAtTime(
      sound ? 0.1 : 0,
      audioContext.currentTime,
      0.25,
    );
  updateUI();
}
function tone(freq, duration = 0.2, volume = 0.04) {
  if (!sound || !audioContext) return;
  const osc = audioContext.createOscillator(),
    gain = audioContext.createGain();
  osc.type = "sine";
  osc.frequency.setValueAtTime(freq, audioContext.currentTime);
  gain.gain.setValueAtTime(volume, audioContext.currentTime);
  gain.gain.exponentialRampToValueAtTime(
    0.0001,
    audioContext.currentTime + duration,
  );
  osc.connect(gain);
  gain.connect(audioContext.destination);
  osc.start();
  osc.stop(audioContext.currentTime + duration);
}
function events() {
  for (const e of game.events.splice(0)) {
    if (e.type === "save") save();
    if (e.type === "message") toast(e.text);
    if (e.type === "region") showArea(e.region);
    if (e.type === "rest") {
      toast(`Resting at ${e.name} · health restored · checkpoint kindled`);
      tone(220, 0.6);
      setTimeout(() => tone(330, 0.7), 180);
    }
    if (e.type === "read")
      showModal(
        "read",
        e.title,
        "WORDS LEFT BEHIND",
        e.text
          .split("\n\n")
          .map((x) => `<p>${x}</p>`)
          .join(""),
        "<button data-close>Leave the inscription <kbd>E</kbd> / <kbd>↵</kbd></button>",
      );
    if (e.type === "loot") {
      const it = items[e.item] || {
        name: "Healing draught",
        description:
          "A small warmth against the cold. Restores 45 health. Press Q to drink.",
        type: "supply",
      };
      tone(440, 0.6);
      setTimeout(() => tone(660, 0.8), 100);
      showModal(
        "loot",
        it.name,
        "SOMETHING REMEMBERED",
        `<div class="loot-icon" aria-hidden="true">${artwork("chest")}</div><p>${it.description}</p><p class="note">${e.count > 1 ? `Collected ×${e.count}. ` : ""}${it.slot ? "Added to your inventory. The first item in each slot equips automatically." : "Added to your belongings."}</p>`,
        "<button data-close>Take it with you <kbd>E</kbd> / <kbd>↵</kbd></button>",
      );
    }
    if (e.type === "respawn") {
      $("fade").style.opacity = "1";
      setTimeout(() => ($("fade").style.opacity = "0"), 250);
      toast(
        e.fell
          ? "The flame calls you back. Your relics remain."
          : "Returned to your resting flame.",
      );
    }
    if (e.type === "jump") tone(e.air ? 190 : 120, 0.12, 0.015);
    if (e.type === "sword-swing") rustle(.17, .055, 950);
    if (e.type === "perfect-dodge") { toast("Perfect dodge · slipped through the attack",1100); rustle(.12,.045,1900); }
    if (e.type === "enemy-hit") { rustle(.1,.06,220); game.shake=Math.max(game.shake,1.3); }
    if (e.type === "enemy-killed") rustle(.3,.05,120);
    if (e.type === "arrow-shot") rustle(.11,.035,1400);
    if (e.type === "land") rustle(.12, Math.min(.07, e.speed / 15000), 180);
    if (e.type === "rest-start") rustle(.32, .025, 350);
    if (e.type === "dash") tone(80, 0.1, 0.02);
    if (e.type === "hurt") tone(54, 0.3, 0.05);
    if (e.type === "bell") {
      renderer.bellRangAt = game.time;
      tone(110, 3, 0.12);
      tone(164, 2, 0.06);
      tone(229, 2.5, 0.04);
    }
    if (e.type === "door") tone(42, 2, 0.1);
    if (e.type === "complete")
      showModal(
        "complete",
        "The vigil has only begun",
        "REGION EXPLORED",
        '<p>Beyond this seal waits the Gatekeeper. For now, the ancient hall is yours to explore.</p><p class="note">The Forsaken Graveyard map ends here. Return to find the relics you missed, ring the bell, or retrace your path through the shortcut. The boss encounter will arrive with combat.</p>',
        "<button data-close>Remain in the hall <kbd>↵</kbd></button>",
      );
  }
}
let noiseBuffer;
function rustle(duration, volume, frequency) {
  if (!sound || !audioContext || audioContext.state !== "running") return;
  if (!noiseBuffer) {
    noiseBuffer = audioContext.createBuffer(1, audioContext.sampleRate, audioContext.sampleRate);
    const samples = noiseBuffer.getChannelData(0);
    for (let i = 0; i < samples.length; i++) samples[i] = Math.random() * 2 - 1;
  }
  const source = audioContext.createBufferSource(), filter = audioContext.createBiquadFilter(), gain = audioContext.createGain();
  source.buffer = noiseBuffer; filter.type = "lowpass"; filter.frequency.value = frequency;
  gain.gain.setValueAtTime(volume, audioContext.currentTime);
  gain.gain.exponentialRampToValueAtTime(.0001, audioContext.currentTime + duration);
  source.connect(filter); filter.connect(gain); gain.connect(audioContext.destination);
  source.start(0, Math.random() * .3, duration); source.stop(audioContext.currentTime + duration + .01);
}
let nextCrackle = 0, lastFootfall = 0;
function updateUI() {
  const action = game.player.action;
  $("action-state").textContent = game.player.weave ? "Perfect weave" : action?.kind === "rest"
    ? (action.time < .65 ? "Bowing to the flame…" : action.time < 1.8 ? "Resting · the flame remembers" : "Rising…")
    : action?.kind === "swing" ? (action.time < .17 ? "Drawing steel" : action.time < .30 ? "Sword stroke" : "Recovering")
    : action?.kind === "dodge" ? "Dodge" : "";
  const uiSignature = JSON.stringify([
    game.state.health,
    game.state.heals,
    game.state.equipped,
    game.state.inventory,
    game.state.flags,
    game.state.visited,
    game.state.finished,
    game.state.checkpoint,
    game.near?.id,
    !!action,
    modal,
    started,
    sound,
    tutorialFor(game.player),
  ]);
  if (uiSignature === updateUI.previous) return;
  updateUI.previous = uiSignature;
  $("health-bar").style.width = `${game.state.health}%`;
  $("health-text").textContent = `${game.state.health} / 100`;
  $("heals").textContent = game.state.heals;
  $("equipment").innerHTML =
    `${items[game.state.equipped.sword]?.name || "Empty hands"} <span>·</span> ${items[game.state.equipped.armor]?.name || "Traveler’s rags"}`;
  $("audio-button").innerHTML = `<kbd>O</kbd> Sound ${sound ? "on" : "off"}`;
  const [a, b] = objectiveFor(game.state);
  $("objective-text").textContent = a;
  $("objective-detail").textContent = b;
  const o = game.near;
  $("interaction").hidden = !o || !!modal || !started || !!action;
  if (o)
    $("interaction").querySelector("span").textContent = {
      flame: "Rest at the flame",
      chest: "Open chest",
      key: "Take the Dungeon Key",
      inscription: "Read inscription",
      door: game.state.flags.includes("dungeon-open")
        ? "Inspect open entrance"
        : "Unlock the ossuary",
      bell: "Ring the forgotten bell",
      lever: "Open the shortcut",
      seal: "Inspect the ancient seal",
    }[o.type];
  const tip = tutorialFor(game.player);
  $("tutorial").hidden = !tip || !!modal || !!game.near;
  $("tutorial").innerHTML = tip;
}
function tutorialFor(p) {
  if (p.x < 700 && !game.state.checkpoint)
    return "<strong>A small mercy.</strong><br><kbd>A</kbd> <kbd>D</kbd> to move. Approach the flame and press <kbd>E</kbd> to rest.";
  if (p.x < 1500)
    return "<strong>Beyond the ruined arch.</strong><br>Hold <kbd>Shift</kbd> to run. Tap or hold <kbd>Space</kbd> for short or high jumps.";
  if (p.x > 1600 && p.x < 2750 && game.state.equipped.sword)
    return "<strong>A blade remembered.</strong><br><kbd>J</kbd> to swing. Press again during the cut to follow through. Watch the dead beyond the chest: <kbd>K</kbd> / <kbd>L</kbd> just before impact weaves through one attack.";
  if (p.x > 2750 && p.x < 3650)
    return "<strong>The road has fallen.</strong><br><kbd>Space</kbd> again in the air to double jump. <kbd>L</kbd> to dash. A lower path catches early falls.";
  if (p.x > 6300 && p.x < 6850)
    return "<strong>Something beneath the mourners.</strong><br><kbd>S</kbd> + <kbd>Space</kbd> to drop through thin ledges. <kbd>W</kbd> / <kbd>S</kbd> to climb ladders.";
  if (p.x > 7000 && p.x < 8250 && p.y < 450)
    return "<strong>Above the sealed road.</strong><br>The bellkeeper’s tomb overlooks the entrance. The balcony ladder leads back down.";
  if (p.x > 9950 && p.x < 10230 && game.state.flags.includes("shortcut-open"))
    return "<strong>The chain road is open.</strong><br>Approach the chain. Hold <kbd>W</kbd> to climb toward the return bridge. <kbd>A</kbd> / <kbd>D</kbd> to step off.";
  return "";
}
window.addEventListener("keydown", (e) => {
  if (
    [
      "Space",
      "ArrowUp",
      "ArrowDown",
      "ArrowLeft",
      "ArrowRight",
    ].includes(e.code)
  )
    e.preventDefault();
  if (e.repeat) return;
  if (e.code === "Tab" && (modal || !started)) {
    e.preventDefault();
    const scope = modal ? $("modal") : $("title-screen");
    const buttons = [...scope.querySelectorAll("button:not(:disabled)")].filter((b) => !b.hidden);
    const index = buttons.indexOf(document.activeElement);
    buttons[(index + (e.shiftKey ? buttons.length - 1 : 1)) % buttons.length]?.focus();
    return;
  }
  if (e.code === "KeyO") {
    toggleSound();
    return;
  }
  if (modal) {
    if (
      !["pause", "inventory", "graphics"].includes(modal) &&
      ["ArrowDown", "ArrowUp", "PageDown", "PageUp"].includes(e.code)
    ) {
      e.preventDefault();
      $("modal")
        .querySelector(".modal-content")
        .scrollBy({
          top:
            (e.code === "ArrowDown" || e.code === "PageDown" ? 1 : -1) *
            (e.code.startsWith("Page") ? 280 : 90),
          behavior: "smooth",
        });
      return;
    }
    if ((e.code === "Enter" || e.code === "Space") && e.target.closest?.("button")) {
      e.preventDefault();
      e.target.closest("button").click();
      return;
    }
    if (
      e.code === "Escape" ||
      (modal === "inventory" && e.code === "KeyI") ||
      (modal === "map" && e.code === "KeyM")
    ) {
      closeModal();
      return;
    }
    if (modal === "pause") {
      if (e.code === "ArrowDown" || e.code === "KeyS") {
        selection = (selection + 1) % 6;
        renderPause();
      } else if (e.code === "ArrowUp" || e.code === "KeyW") {
        selection = (selection + 5) % 6;
        renderPause();
      } else if (e.code === "Enter") selectPause();
    } else if (modal === "graphics") {
      if (["ArrowDown", "ArrowUp", "KeyW", "KeyS"].includes(e.code)) {
        selection = 1 - selection;
        renderGraphics();
      }
      if (e.code === "Enter") applyQuality(selection ? "low" : "standard");
    } else if (modal === "inventory") {
      if (e.code === "ArrowDown" || e.code === "ArrowRight") {
        selection = Math.min(game.state.inventory.length - 1, selection + 1);
        renderInventory();
      }
      if (e.code === "ArrowUp" || e.code === "ArrowLeft") {
        selection = Math.max(0, selection - 1);
        renderInventory();
      }
      if (e.code === "Enter" || e.code === "KeyE") {
        if (game.equip(game.state.inventory[selection])) {
          events();
          renderInventory();
        }
      }
    } else if (e.code === "Enter" || e.code === "KeyE") {
      if (modal === "reset") newGame();
      else closeModal();
    }
    return;
  }
  if (!started) {
    if (e.code === "KeyG") graphics();
    else if (e.code === "KeyC" && !$("continue-button").hidden) start("checkpoint");
    else if (["ArrowUp", "ArrowDown"].includes(e.code)) {
      const buttons = [...$("title-screen").querySelectorAll(".title-menu button:not(:disabled)")].filter((b) => !b.hidden);
      const index = buttons.indexOf(document.activeElement);
      buttons[(index + (e.code === "ArrowUp" ? buttons.length - 1 : 1)) % buttons.length]?.focus();
    } else if (e.code === "Enter" || e.code === "Space") {
      e.preventDefault();
      const button = e.target.closest?.("button");
      if (button) button.click();
      else start();
    }
    return;
  }
  if (e.code === "Escape") {
    pause();
    return;
  }
  if (e.code === "KeyG") {
    graphics();
    return;
  }
  if (e.code === "KeyI" || e.code === "Tab") {
    e.preventDefault();
    inventory();
    return;
  }
  if (e.code === "KeyM") {
    map();
    return;
  }
  held.add(e.code);
  pressed.add(e.code);
});
window.addEventListener("keyup", (e) => {
  held.delete(e.code);
  released.add(e.code);
});
window.addEventListener("blur", () => {
  held.clear();
  pressed.clear();
  if (started && !modal) pause();
});
document.addEventListener("visibilitychange", () => {
  if (document.hidden && started) {
    held.clear();
    pressed.clear();
    if (!modal) pause();
  }
});
$("start-button").addEventListener("click", () => start());
$("continue-button").addEventListener("click", () => start("checkpoint"));
$("title-graphics-button").addEventListener("click", graphics);
$("inventory-button").addEventListener("click", inventory);
$("map-button").addEventListener("click", map);
$("pause-button").addEventListener("click", pause);
$("audio-button").addEventListener("click", toggleSound);
$("graphics-button").addEventListener("click", graphics);
$("modal").addEventListener("click", (e) => {
  const b = e.target.closest("button");
  if (!b) return;
  if (b.hasAttribute("data-close") || b.hasAttribute("data-resume"))
    closeModal();
  else if (b.hasAttribute("data-checkpoint")) {
    game.respawn();
    closeModal();
  } else if (b.hasAttribute("data-reset")) confirmReset();
  else if (b.hasAttribute("data-opening")) {
    enterOpening(game);
    closeModal();
    showArea(regions[0]);
    updateUI();
  } else if (b.hasAttribute("data-title")) title();
  else if (b.hasAttribute("data-settings")) graphics();
  else if (b.dataset.quality) applyQuality(b.dataset.quality);
  else if (b.hasAttribute("data-new")) newGame();
  else if (b.dataset.equip) {
    game.equip(b.dataset.equip);
    events();
    renderInventory();
  }
});
function frame(now) {
  if (
    now - last > 0 &&
    started &&
    !modal &&
    document.visibilityState === "visible"
  ) {
    frameTimes.push(now - last);
    if (frameTimes.length > 300) frameTimes.shift();
  }
  const dt = Math.min(.1, (now - last) / 1000);
  last = now;
  game.viewport = { width: renderer.width };
  if (started && !modal) {
    game.update(dt, {
      left: held.has("KeyA") || held.has("ArrowLeft"),
      right: held.has("KeyD") || held.has("ArrowRight"),
      up: held.has("KeyW") || held.has("ArrowUp"),
      down: held.has("KeyS") || held.has("ArrowDown"),
      sprint: held.has("ShiftLeft") || held.has("ShiftRight"),
      jump: pressed.has("Space"),
      jumpRelease: released.has("Space"),
      dash: pressed.has("KeyL") || pressed.has("KeyK"),
      attack: pressed.has("KeyJ"),
      interact: pressed.has("KeyE"),
      heal: pressed.has("KeyQ"),
    });
    events();
    updateUI();
    if (sound && game.near?.type === "flame" && game.time > nextCrackle) {
      nextCrackle = game.time + .12 + Math.random() * .4;
      rustle(.025 + Math.random() * .05, .015, 1500 + Math.random() * 1600);
    }
    const footfall = Math.floor((game.player.motion?.phase || 0) * 2);
    if (footfall !== lastFootfall && game.player.grounded && !game.player.action) rustle(.055, .018, 240);
    lastFootfall = footfall;
    if (sound && game.time > nextAmbience) {
      nextAmbience = game.time + 6 + Math.random() * 3;
      if (game.region?.id === "vigil") {
        tone(34, 0.8, 0.07);
        setTimeout(() => tone(29, 0.7, 0.05), 580);
        game.shake = 1.6;
      } else if (game.player.y > 800) {
        tone(70 + Math.random() * 60, 1.6, 0.018);
      } else tone(48 + Math.random() * 12, 3, 0.016);
    }
  } else game.time += dt;
  pressed.clear();
  released.clear();
  if (started) renderer.draw(game);
  requestAnimationFrame(frame);
}
requestAnimationFrame(frame);
// Named export supports inspection by development tools without a global hook.
export { game };
export { renderer };
export function performanceSnapshot() {
  const times = [...frameTimes].sort((a, b) => a - b);
  return {
    ...renderer.metrics(),
    frames: times.length,
    fps: times.length
      ? 1000 / (times.reduce((a, b) => a + b, 0) / times.length)
      : null,
    frameMsP95: times[Math.floor(times.length * 0.95)] || 0,
  };
}
loadArtwork();
