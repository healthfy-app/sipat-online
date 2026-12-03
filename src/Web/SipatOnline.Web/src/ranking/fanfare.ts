/**
 * A short trumpet fanfare for whoever opens the games ranking, made right here in the browser (no sound file to
 * download): brassy notes going up and a long one at the end, with a little vibrato.
 *
 * A browser lets a page sound only after the person has touched it, so it plays when they came to the ranking by a
 * tap or a click; opened straight from the address bar it stays quiet, and nothing waits to play later.
 */

// G4 C5 E5 G5 · E5 G5: when it starts (s), how long it holds (s), and which note (Hz)
const NOTES: [number, number, number][] = [
  [0, 0.1, 392.0], [0.12, 0.1, 523.25], [0.24, 0.1, 659.25], [0.36, 0.2, 783.99],
  [0.6, 0.1, 659.25], [0.72, 0.75, 783.99],
];

let context: AudioContext | null = null;

export function playFanfare(): void {
  // only a page the person has already touched may sound
  const activation = (navigator as Navigator & { userActivation?: { hasBeenActive: boolean } }).userActivation;
  if (activation && !activation.hasBeenActive) return;
  try {
    context ??= new AudioContext();
  } catch { return; }
  const audio = context;
  const sound = () => {
    const out = audio.createGain();
    out.gain.value = 0.16;
    out.connect(audio.destination);
    const begin = audio.currentTime + 0.05;
    for (const [at, hold, frequency] of NOTES) trumpet(audio, out, begin + at, hold, frequency);
  };
  if (audio.state === 'running') sound();
  // a context that comes suspended is started now, while the page still counts as touched; if it will not, silence
  else void audio.resume().then(() => { if (audio.state === 'running') sound(); }, () => undefined);
}

/** One note of brass: two buzzing voices a hair apart, through a filter that opens as the note is blown. */
function trumpet(audio: AudioContext, out: AudioNode, start: number, hold: number, frequency: number) {
  const end = start + hold;
  const volume = audio.createGain();
  volume.gain.setValueAtTime(0.0001, start);
  volume.gain.exponentialRampToValueAtTime(1, start + 0.03);
  volume.gain.setValueAtTime(0.85, end);
  volume.gain.exponentialRampToValueAtTime(0.0001, end + 0.09);

  const tone = audio.createBiquadFilter();
  tone.type = 'lowpass';
  tone.Q.value = 2;
  tone.frequency.setValueAtTime(700, start);
  tone.frequency.exponentialRampToValueAtTime(3200, start + 0.04);
  tone.frequency.exponentialRampToValueAtTime(1900, start + Math.min(0.25, hold));
  tone.connect(volume).connect(out);

  // the long notes sing a little
  const vibrato = hold > 0.3 ? audio.createOscillator() : null;
  const depth = vibrato ? audio.createGain() : null;
  if (vibrato && depth) {
    vibrato.frequency.value = 5.5;
    depth.gain.setValueAtTime(0, start);
    depth.gain.linearRampToValueAtTime(frequency * 0.008, start + 0.3);
    vibrato.connect(depth);
    vibrato.start(start);
    vibrato.stop(end + 0.1);
  }

  for (const detune of [-5, 5]) {
    const voice = audio.createOscillator();
    voice.type = 'sawtooth';
    voice.frequency.value = frequency;
    voice.detune.value = detune;
    if (depth) depth.connect(voice.frequency);
    voice.connect(tone);
    voice.start(start);
    voice.stop(end + 0.1);
  }
}
