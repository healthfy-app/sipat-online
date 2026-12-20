import { useState } from 'react';
import { createRoot } from 'react-dom/client';
import { SipatVideoPlayer, type PlayerEvent } from '../src';

/**
 * The Libras bench: the player as the participant has it (subtitles in two languages, two qualities, the avatar),
 * at the width asked in the address (?w=1100), and a record of everything the player and the avatar say to each
 * other, each with the clock and the video's time, kept in `window.__lab.log` to be read from the console.
 */
interface Note { t: number; video: number | null; kind: string; data?: unknown }
interface AvatarWindow extends Window { __labHeard?: boolean; __labPixels?: boolean }

const log: Note[] = [];
const videoTime = () => {
  const time = document.querySelector('video')?.currentTime;
  return typeof time === 'number' ? Math.round(time * 1000) / 1000 : null;
};
const note = (kind: string, data?: unknown) => { log.push({ t: Math.round(performance.now()), video: videoTime(), kind, data }); };

// what the avatar says to the player
window.addEventListener('message', event => {
  if (event.data?.type !== 'unity_event') return;
  // the download's progress comes dozens of times: only its steps are kept
  if (event.data.event === 'update_progress') {
    const step = Math.round(Number(event.data.data) * 10) / 10;
    if (log.some(item => item.kind === 'avatar:update_progress' && item.data === step)) return;
    note('avatar:update_progress', step);
    return;
  }
  note(`avatar:${event.data.event}`, event.data.data);
});

/** What the avatar's picture shows at its middle and at a corner: nothing yet, white, or the avatar on a clear ground. */
let picture = '';
/** How much the avatar's picture changed from one look to the next, twenty times a second: [clock, change 0-255]. */
const motion: Array<[number, number]> = [];
const motionColumns = [0.3, 0.5, 0.7];
function watchPicture(win: AvatarWindow) {
  if (win.__labPixels) return;
  win.__labPixels = true;
  const raf = win.requestAnimationFrame.bind(win);
  const pixel = new Uint8Array(4);
  let looked = 0;
  let before: Uint8Array | null = null;
  // read right after the avatar drew its frame: the drawing is gone once the browser has shown it
  win.requestAnimationFrame = callback => raf(time => {
    callback(time);
    const canvas = win.document.querySelector('canvas');
    const gl = canvas?.getContext('webgl') as WebGLRenderingContext | null;
    if (!canvas || !gl) return;
    const read = (x: number, y: number) => { gl.readPixels(Math.floor(canvas.width * x), Math.floor(canvas.height * y), 1, 1, gl.RGBA, gl.UNSIGNED_BYTE, pixel); return Array.from(pixel).join(','); };
    const now = `corner ${read(0.04, 0.96)} middle ${read(0.5, 0.45)}`;
    if (now !== picture) { picture = now; note('picture', now); }
    // three columns of the picture, through the body and both arms: how different they are from the last look
    const clock = performance.now();
    if (clock - looked < 50) return;
    looked = clock;
    const height = canvas.height;
    const strip = new Uint8Array(motionColumns.length * height * 4);
    motionColumns.forEach((x, index) => gl.readPixels(Math.floor(canvas.width * x), 0, 1, height, gl.RGBA, gl.UNSIGNED_BYTE, strip.subarray(index * height * 4, (index + 1) * height * 4)));
    if (before && before.length === strip.length) {
      let sum = 0;
      for (let index = 0; index < strip.length; index++) sum += Math.abs(strip[index] - before[index]);
      motion.push([Math.round(clock), Math.round(sum / strip.length * 100) / 100]);
    }
    before = strip;
  });
}

/** What the player says to the avatar is heard inside the avatar's own frame (it is served by this same address). */
function listenInside(frame: HTMLIFrameElement) {
  const win = frame.contentWindow as AvatarWindow | null;
  if (!win) return;
  try {
    watchPicture(win);
    if (win.__labHeard) return;
    win.__labHeard = true;
    win.addEventListener('message', event => { if (event.data?.type === 'unity') note(`player:${event.data.method}`, event.data.params); });
  } catch { note('frame:closed'); }
}

const seen = new WeakSet<HTMLIFrameElement>();
let box = '';
new MutationObserver(() => {
  for (const frame of document.querySelectorAll<HTMLIFrameElement>('iframe.sipat-player-libras-avatar')) {
    if (seen.has(frame)) continue;
    seen.add(frame);
    note('frame:added', frame.getAttribute('src'));
    listenInside(frame);
    frame.addEventListener('load', () => { note('frame:load'); listenInside(frame); });
  }
  const libras = document.querySelector('.sipat-player-libras');
  const status = libras?.querySelector('.sipat-player-libras-status');
  const now = !libras ? 'no box' : status ? `status: ${status.textContent?.replace(/\d+%/, 'N%')}` : 'box, no status';
  if (now !== box) { box = now; note('box', now); }
}).observe(document.documentElement, { childList: true, subtree: true, characterData: true });

const captions = [
  { src: '/legendas.pt-BR.vtt', language: 'pt-BR', label: 'Português' },
  { src: '/legendas.pt-BR.vtt', language: 'es', label: 'Español' },
];
const sources = [{ src: '/teste.mp4', quality: '720p' as const }, { src: '/teste.mp4', quality: '480p' as const }];
const parameters = new URLSearchParams(window.location.search);
const width = Number(parameters.get('w')) || 0;

function Lab() {
  const [round, setRound] = useState(0);
  const onEvent = (event: PlayerEvent) => { if (event.type === 'save') return Promise.resolve(true); };
  return <main style={{ padding: width ? 16 : 0 }}>
    <div id="palco" style={{ width: width ? `${width}px` : '100vw', maxWidth: '100%', aspectRatio: '16 / 9', maxHeight: width ? undefined : '100vh' }}>
      <SipatVideoPlayer
        captions={captions} key={round} onEvent={onEvent} signLanguage={parameters.has('semlibras') ? null : '/libras.vtt'}
        sources={sources} title="Vídeo de teste do Libras" />
    </div>
    <p style={{ margin: '12px 16px' }}>
      <button id="outro" onClick={() => { note('lab:another video'); setRound(value => value + 1); }} type="button">Abrir outro vídeo nesta aba</button>
    </p>
  </main>;
}

Object.assign(window, { __lab: { log, note, motion } });
note('lab:start');
createRoot(document.getElementById('root')!).render(<Lab />);
