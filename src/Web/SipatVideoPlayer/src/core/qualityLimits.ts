// Server-side limits (POST playback-quality).
export const MAX_STARTUP_MS = 600_000;
export const MAX_STALL_COUNT = 10_000;
export const MAX_DURATION_MS = 21_600_000;
export const MAX_QUALITY_SWITCHES = 1000;

export function clampInt(value: number, max: number): number {
  if (!Number.isFinite(value)) return 0;
  return Math.min(max, Math.max(0, Math.round(value)));
}
