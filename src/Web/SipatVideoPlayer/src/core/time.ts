export const toMs = (seconds: number) => Math.floor(seconds * 1000);
export const clamp = (value: number, min: number, max: number) => Math.min(max, Math.max(min, value));
