import { useSyncExternalStore } from 'react';

/**
 * Every sound of the games is made here, in the browser: no file to download. One switch silences sound and vibration,
 * and the device remembers it.
 */
interface Note { at?: number; from: number; to?: number; length: number; gain: number; wave?: OscillatorType; /** Air instead of a note: how narrow its band is. */ air?: number }

const tunes = {
  tap: [{ from: 430, to: 540, length: 0.06, gain: 0.1, wave: 'triangle' }],
  hit: [{ from: 659, length: 0.1, gain: 0.14, wave: 'triangle' }, { at: 0.08, from: 880, length: 0.18, gain: 0.14, wave: 'triangle' }],
  miss: [{ from: 230, to: 150, length: 0.22, gain: 0.16 }],
  flip: [{ from: 1800, to: 900, length: 0.07, gain: 0.12, air: 1.2 }],
  snap: [{ from: 2400, length: 0.03, gain: 0.2, air: 2 }, { at: 0.02, from: 520, to: 700, length: 0.09, gain: 0.12, wave: 'triangle' }],
  tick: [{ from: 880, length: 0.045, gain: 0.05, wave: 'square' }],
  go: [{ from: 523, length: 0.12, gain: 0.13, wave: 'triangle' }, { at: 0.1, from: 784, length: 0.3, gain: 0.15, wave: 'triangle' }],
  star: [{ from: 1047, length: 0.16, gain: 0.11, wave: 'triangle' }, { at: 0.05, from: 1568, length: 0.24, gain: 0.07 }],
  win: [523, 659, 784, 1047].map((from, place) => ({ at: place * 0.09, from, length: 0.32, gain: 0.12, wave: 'triangle' as const })),
  swish: [{ from: 700, to: 2600, length: 0.16, gain: 0.2, air: 1.4 }],
} satisfies Record<string, Note[]>;
export type SoundName = keyof typeof tunes;

const storageKey = 'sipat.games.quiet';
const listeners = new Set<() => void>();
let quiet: boolean | null = null;

function isQuiet() {
  if (quiet === null) {
    try { quiet = window.localStorage.getItem(storageKey) === '1'; } catch { quiet = false; }
  }
  return quiet;
}

export function setQuiet(next: boolean) {
  quiet = next;
  try { window.localStorage.setItem(storageKey, next ? '1' : '0'); } catch { /* a private window: it holds until it closes */ }
  if (desk) desk.out.gain.setTargetAtTime(next ? 0 : 1, desk.context.currentTime, 0.02);
  listeners.forEach(listener => listener());
}

/** Whether the person silenced the games. */
export function useQuiet() {
  return useSyncExternalStore(listener => { listeners.add(listener); return () => { listeners.delete(listener); }; }, isQuiet);
}

let desk: { context: AudioContext; out: GainNode; air: AudioBuffer } | null = null;
/** Made at the first sound, which always comes after a tap: before one, browsers keep the audio asleep. */
function openDesk() {
  if (typeof window.AudioContext === 'undefined') return null;
  if (!desk) {
    const context = new AudioContext();
    const out = context.createGain();
    out.connect(context.destination);
    const air = context.createBuffer(1, context.sampleRate, context.sampleRate);
    const samples = air.getChannelData(0);
    for (let place = 0; place < samples.length; place++) samples[place] = Math.random() * 2 - 1;
    desk = { context, out, air };
  }
  // asleep, or stopped by a phone call
  if (desk.context.state !== 'running') void desk.context.resume().catch(() => undefined);
  return desk;
}

/** Plays a sound; `raise` lifts it by semitones (a streak climbs). */
export function play(name: SoundName, raise = 0) {
  if (isQuiet()) return;
  const ready = openDesk();
  if (!ready) return;
  const { context, out, air } = ready;
  const lift = 2 ** (raise / 12);
  for (const note of tunes[name] as Note[]) {
    const start = context.currentTime + (note.at ?? 0);
    const end = start + note.length;
    const level = context.createGain();
    level.gain.setValueAtTime(0.0001, start);
    level.gain.exponentialRampToValueAtTime(note.gain, start + 0.008);
    level.gain.exponentialRampToValueAtTime(0.0001, end);
    level.connect(out);
    if (note.air) {
      const source = context.createBufferSource();
      source.buffer = air;
      const filter = context.createBiquadFilter();
      filter.type = 'bandpass'; filter.Q.value = note.air;
      filter.frequency.setValueAtTime(note.from, start);
      filter.frequency.exponentialRampToValueAtTime(note.to ?? note.from, end);
      source.connect(filter).connect(level);
      source.start(start, Math.random() * 0.5); source.stop(end);
    } else {
      const source = context.createOscillator();
      source.type = note.wave ?? 'sine';
      source.frequency.setValueAtTime(note.from * lift, start);
      source.frequency.exponentialRampToValueAtTime((note.to ?? note.from) * lift, end);
      source.connect(level);
      source.start(start); source.stop(end + 0.02);
    }
  }
}

/** A touch of vibration where the device has it: short for right, two for wrong. */
export function buzz(pattern: number | number[]) {
  if (isQuiet() || typeof navigator.vibrate !== 'function') return;
  try { navigator.vibrate(pattern); } catch { /* the browser refused it: the game goes on without it */ }
}
