export const toMs = (seconds: number) => Math.floor(seconds * 1000);
export const clamp = (value: number, min: number, max: number) => Math.min(max, Math.max(min, value));

/** A time as the player writes it: 1:05, or 1:02:03 past an hour. */
export function clock(total: number) {
  const seconds = Math.max(0, Math.floor(total));
  const hours = Math.floor(seconds / 3600);
  const rest = `${String(Math.floor(seconds % 3600 / 60)).padStart(hours ? 2 : 1, '0')}:${String(seconds % 60).padStart(2, '0')}`;
  return hours ? `${hours}:${rest}` : rest;
}
