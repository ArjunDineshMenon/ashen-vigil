import { Game, freshState } from "./engine.js";
import { objects, regions, regionAt } from "./world.js";

// Revisit the opening without replacing inventory, flags or the saved flame.
export function enterOpening(game) {
  const opening = new Game(freshState());
  game.player = opening.player;
  game.camera = opening.camera;
  game.region = regionAt(game.player.x, game.player.y + game.player.h);
  game.near = null;
  game.events.length = 0;
  game.particlePool.push(...game.particles.splice(0));
  game.shake = 0;
}

export function checkpointName(state) {
  const flame = objects.find((o) => o.id === state.checkpoint);
  return flame
    ? regionAt(flame.x, flame.y)?.name || flame.name
    : regions[0].name;
}
