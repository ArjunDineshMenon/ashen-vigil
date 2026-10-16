// Shared world-space surface sampling for collision, artwork and object anchors.
export const MAX_WALKABLE_SLOPE = Math.tan(Math.PI / 6);
export function surfaceHeight(platform, worldX) {
  const points = platform.surface;
  if (!points?.length) return platform.y;
  const x = Math.max(0, Math.min(platform.w, worldX - platform.x));
  for (let i = 1; i < points.length; i++) {
    const [ax, ay] = points[i - 1],
      [bx, by] = points[i];
    if (x <= bx) return platform.y + ay + ((by - ay) * (x - ax)) / (bx - ax);
  }
  return platform.y + points.at(-1)[1];
}
export function surfaceSlope(platform, worldX) {
  const points = platform.surface;
  if (!points?.length) return 0;
  const x = Math.max(0, Math.min(platform.w, worldX - platform.x));
  for (let i = 1; i < points.length; i++) {
    if (x <= points[i][0])
      return (
        (points[i][1] - points[i - 1][1]) / (points[i][0] - points[i - 1][0])
      );
  }
  return 0;
}
export function followsSurface(platform, player, previousX, previousFeet) {
  const center = player.x + player.w / 2;
  if (center < platform.x || center > platform.x + platform.w) return false;
  if (Math.abs(surfaceSlope(platform, center)) > MAX_WALKABLE_SLOPE)
    return false;
  const oldHeight = surfaceHeight(platform, previousX + player.w / 2);
  return (
    Math.abs(previousFeet - oldHeight) <= 3 &&
    Math.abs(surfaceHeight(platform, center) - oldHeight) <=
      Math.abs(player.x - previousX) * MAX_WALKABLE_SLOPE + 2
  );
}
