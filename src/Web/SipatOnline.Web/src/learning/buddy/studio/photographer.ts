import type { BuddyBrand } from '@/branding';
import { gather, type Dress } from '../pieces/dress';
import type { Shot } from '../shots';
import type { Look } from '../traits/fields';
import { openStudio, type Studio } from './studio';

/**
 * The pictures of the characters. They are not files: the device takes each one when somebody is about to see it, with
 * the pieces, the light and the colours of the character that moves. One camera nobody sees takes them all, one after
 * the other, and is put away when no picture has been asked for in a while.
 */

interface PictureOrder {
  look: Look;
  brand: BuddyBrand;
  shot: Shot;
  /** where the picture goes, already in its size */
  canvas: HTMLCanvasElement;
  done(taken: boolean): void;
}

/** how many milliseconds of pictures the page can take without stopping, and how many the camera waits for another order */
const breath = 8;
const patience = 20_000;

let studio: Studio | null = null;
let working = false;
let leaving = 0;
const ready: { order: PictureOrder; dress: Dress }[] = [];

const pause = () => new Promise(resolve => { window.setTimeout(resolve); });

async function work() {
  if (working) return;
  working = true;
  window.clearTimeout(leaving);
  try {
    // the browser may have taken the graphics away while nobody was looking
    if (studio?.lost()) { studio.close(); studio = null; }
    studio ??= await openStudio();
    let since = performance.now();
    for (let next = ready.shift(); next; next = ready.shift()) {
      next.order.done(studio.take(next.order.canvas, next.order.shot, next.dress));
      if (performance.now() - since > breath) { await pause(); since = performance.now(); }
    }
  } catch (reason) {
    // the device refused one more drawing: what asked for a picture shows something else in its place
    console.warn('Este aparelho não desenhou a foto do personagem.', reason);
    ready.splice(0).forEach(({ order }) => order.done(false));
  }
  working = false;
  leaving = window.setTimeout(() => { if (!working) { studio?.close(); studio = null; } }, patience);
}

/** Takes a picture as soon as the pieces of the look are here; what comes back gives up on it. */
export function takePicture(order: PictureOrder): () => void {
  let wanted = true;
  gather(order.look, order.brand).then(dress => {
    if (!wanted) return;
    ready.push({ order, dress });
    void work();
  }, (reason: unknown) => {
    console.warn('Uma peça do personagem não carregou.', reason);
    if (wanted) order.done(false);
  });
  return () => {
    wanted = false;
    const at = ready.findIndex(waiting => waiting.order === order);
    if (at >= 0) ready.splice(at, 1);
  };
}
