/**
 * A short trumpet fanfare for whoever opens the games ranking, made right here in the browser (no sound file to
 * download). To sound like a trumpet and not like a synthesizer it does what a player does: each note starts with a
 * puff of breath and a pitch that slides up into place, it grows brighter as it grows louder, the long note sings a
 * little, and all of it rings in a small room.
 *
 * A browser lets a page sound only after the person has touched it, so it plays when they came to the ranking by a
 * tap or a click; opened straight from the address bar it stays quiet, and nothing waits to play later.
 */

// G4 C5 E5 G5 · E5 G5: when it starts (s), how long it holds (s), which note (Hz) and how strong (0–1)
const NOTES: [number, number, number, number][] = [
  [0, 0.13, 392.0, 0.75], [0.15, 0.13, 523.25, 0.8], [0.3, 0.13, 659.25, 0.85], [0.45, 0.26, 783.99, 1],
  [0.75, 0.13, 659.25, 0.8], [0.9, 0.95, 783.99, 1],
];

let context: AudioContext | null = null;
let room: ConvolverNode | null = null;
let brass: PeriodicWave | null = null;

export function playFanfare(): void {
  // only a page the person has already touched may sound
  const activation = (navigator as Navigator & { userActivation?: { hasBeenActive: boolean } }).userActivation;
  if (activation && !activation.hasBeenActive) return;
  try {
    context ??= new AudioContext();
  } catch { return; }
  const audio = context;
  const sound = () => {
    const out = mix(audio);
    const begin = audio.currentTime + 0.06;
    for (const [at, hold, frequency, strength] of NOTES) trumpet(audio, out, begin + at, hold, frequency, strength);
  };
  if (audio.state === 'running') sound();
  // a context that comes suspended is started now, while the page still counts as touched; if it will not, silence
  else void audio.resume().then(() => { if (audio.state === 'running') sound(); }, () => undefined);
}

/** Where the notes go: straight out, and a part of them through a small room. */
function mix(audio: AudioContext): AudioNode {
  const out = audio.createGain();
  out.gain.value = 0.32;
  out.connect(audio.destination);
  room ??= smallRoom(audio);
  const wet = audio.createGain();
  wet.gain.value = 0.28;
  out.connect(wet).connect(room).connect(audio.destination);
  return out;
}

/** The echo of a small hall: noise that dies away in a little over a second. */
function smallRoom(audio: AudioContext): ConvolverNode {
  const seconds = 1.3;
  const length = Math.floor(audio.sampleRate * seconds);
  const echo = audio.createBuffer(2, length, audio.sampleRate);
  for (let channel = 0; channel < 2; channel++) {
    const data = echo.getChannelData(channel);
    for (let index = 0; index < length; index++) data[index] = (Math.random() * 2 - 1) * (1 - index / length) ** 3;
  }
  const convolver = audio.createConvolver();
  convolver.buffer = echo;
  return convolver;
}

/** The colour of a trumpet: strong low harmonics and a long bright tail. */
function brassWave(audio: AudioContext): PeriodicWave {
  const harmonics = [0, 1, 0.9, 0.78, 0.66, 0.55, 0.44, 0.35, 0.27, 0.2, 0.15, 0.11, 0.08, 0.06, 0.045, 0.03];
  return audio.createPeriodicWave(new Float32Array(harmonics), new Float32Array(harmonics.length));
}

function trumpet(audio: AudioContext, out: AudioNode, start: number, hold: number, frequency: number, strength: number) {
  const end = start + hold;
  const release = 0.12;
  brass ??= brassWave(audio);

  // the loudness: a quick attack, a small dip after it, and the note held
  const volume = audio.createGain();
  volume.gain.setValueAtTime(0.0001, start);
  volume.gain.exponentialRampToValueAtTime(strength, start + 0.045);
  volume.gain.exponentialRampToValueAtTime(strength * 0.78, start + 0.12);
  volume.gain.setValueAtTime(strength * 0.78, end);
  volume.gain.exponentialRampToValueAtTime(0.0001, end + release);

  // brass is brighter when it is louder: the filter opens with the attack and settles with the note
  const tone = audio.createBiquadFilter();
  tone.type = 'lowpass';
  tone.Q.value = 0.9;
  tone.frequency.setValueAtTime(frequency * 1.5, start);
  tone.frequency.exponentialRampToValueAtTime(frequency * 9 * strength, start + 0.05);
  tone.frequency.exponentialRampToValueAtTime(frequency * 5.5, start + 0.18);
  tone.frequency.setValueAtTime(frequency * 5.5, end);
  tone.frequency.exponentialRampToValueAtTime(frequency * 1.5, end + release);
  tone.connect(volume).connect(out);

  const voice = audio.createOscillator();
  voice.setPeriodicWave(brass);
  // the lips find the note: it starts a little flat and slides up into place
  voice.frequency.setValueAtTime(frequency * 0.97, start);
  voice.frequency.exponentialRampToValueAtTime(frequency, start + 0.035);
  voice.connect(tone);

  // the long note sings: a slow vibrato that comes in after the note is held
  if (hold > 0.4) {
    const vibrato = audio.createOscillator();
    const depth = audio.createGain();
    vibrato.frequency.value = 5.2;
    depth.gain.setValueAtTime(0, start);
    depth.gain.setValueAtTime(0, start + 0.25);
    depth.gain.linearRampToValueAtTime(frequency * 0.006, start + 0.6);
    vibrato.connect(depth).connect(voice.frequency);
    vibrato.start(start);
    vibrato.stop(end + release);
  }

  voice.start(start);
  voice.stop(end + release + 0.02);

  // the breath at the start of each note
  const breath = audio.createBufferSource();
  const length = Math.floor(audio.sampleRate * 0.06);
  const noise = audio.createBuffer(1, length, audio.sampleRate);
  const data = noise.getChannelData(0);
  for (let index = 0; index < length; index++) data[index] = Math.random() * 2 - 1;
  breath.buffer = noise;
  const band = audio.createBiquadFilter();
  band.type = 'bandpass';
  band.frequency.value = frequency * 3;
  band.Q.value = 1.2;
  const puff = audio.createGain();
  puff.gain.setValueAtTime(0.0001, start);
  puff.gain.exponentialRampToValueAtTime(0.12 * strength, start + 0.01);
  puff.gain.exponentialRampToValueAtTime(0.0001, start + 0.06);
  breath.connect(band).connect(puff).connect(out);
  breath.start(start);
}
