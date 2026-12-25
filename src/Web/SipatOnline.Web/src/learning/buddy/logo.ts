import type { BuddyBrand } from '@/branding';
import { colors } from '@/ui/colors';
import { sipatMark } from './buddyColors';
import { brightness, colorOf, lightOf, toLinear, writtenOf } from './light';

/**
 * The logo of the company, drawn when a character is shown. No file of the library is of any company: the pieces say
 * where the logo goes, and what fills that comes from the company at that moment, so a company that changes its logo
 * changes every character at once.
 */

/** The logo as points, always in the same size: a drawing (svg) has no points of its own to be cut from. */
export type Logo = HTMLCanvasElement;
const across = 1024;
function pointsOf(picture: HTMLImageElement): Logo | null {
  const canvas = document.createElement('canvas');
  const context = canvas.getContext('2d');
  const scale = across / Math.max(picture.naturalWidth, picture.naturalHeight);
  if (!context || !Number.isFinite(scale)) return null;
  canvas.width = Math.max(1, Math.round(picture.naturalWidth * scale));
  canvas.height = Math.max(1, Math.round(picture.naturalHeight * scale));
  context.imageSmoothingQuality = 'high';
  context.drawImage(picture, 0, 0, canvas.width, canvas.height);
  return canvas;
}

const pictures = new Map<string, Promise<Logo | null>>();

/** The logo of the company, ready to be drawn; null when it has none, or when its file does not come. */
export function loadLogo(address: string | null): Promise<Logo | null> {
  if (!address) return Promise.resolve(null);
  const known = pictures.get(address);
  if (known) return known;
  const coming = new Promise<Logo | null>(resolve => {
    const picture = new Image();
    // a logo kept somewhere else has to say it may be drawn here; the company's own, from this very address, always may
    if (/^https?:/i.test(address) && !address.startsWith(window.location.origin)) picture.crossOrigin = 'anonymous';
    picture.decoding = 'async';
    picture.onload = () => resolve(pointsOf(picture));
    picture.onerror = () => { pictures.delete(address); resolve(null); };
    picture.src = address;
  });
  pictures.set(address, coming);
  return coming;
}

/** Where the logo really is in its picture, and what it has behind it. */
interface Mark {
  left: number;
  top: number;
  wide: number;
  tall: number;
  /** the colour of its own background, when the picture brings one */
  ground: string | null;
  /** a light one, made to be seen on something dark */
  pale: boolean;
}

/** The one colour a picture has in its four corners; null when it is clear there, or a scene. */
function groundOf(data: Uint8ClampedArray, wide: number, tall: number): number[] | null {
  const corners = [0, wide - 1, (tall - 1) * wide, tall * wide - 1].map(at => [...data.subarray(at * 4, at * 4 + 4)]);
  return corners.every(corner => corner[3] > 250 && corner.every((value, part) => Math.abs(value - corners[0][part]) < 14)) ? corners[0].slice(0, 3) : null;
}

/** The logo without the empty margins around it. */
function readLogo(logo: Logo): Mark {
  const whole: Mark = { left: 0, top: 0, wide: logo.width, tall: logo.height, ground: null, pale: false };
  const scale = 200 / across;
  const probe = document.createElement('canvas');
  const wide = probe.width = Math.max(1, Math.round(logo.width * scale));
  const tall = probe.height = Math.max(1, Math.round(logo.height * scale));
  const context = probe.getContext('2d', { willReadFrequently: true });
  if (!context) return whole;
  try {
    context.drawImage(logo, 0, 0, wide, tall);
    const { data } = context.getImageData(0, 0, wide, tall);
    const ground = groundOf(data, wide, tall);
    const empty = (at: number) => (ground ? ground.every((value, part) => Math.abs(value - data[at + part]) < 26) : data[at + 3] < 24);
    let left = wide, right = -1, top = tall, bottom = -1, light = 0, seen = 0;
    for (let y = 0; y < tall; y += 1) for (let x = 0; x < wide; x += 1) {
      const at = (y * wide + x) * 4;
      if (empty(at)) continue;
      left = Math.min(left, x); right = Math.max(right, x); top = Math.min(top, y); bottom = Math.max(bottom, y);
      const weight = data[at + 3] / 255;
      light += brightness(toLinear(data[at] / 255), toLinear(data[at + 1] / 255), toLinear(data[at + 2] / 255)) * weight;
      seen += weight;
    }
    if (right < left || !seen) return whole;
    return {
      left: left / scale, top: top / scale, wide: (right - left + 1) / scale, tall: (bottom - top + 1) / scale,
      ground: ground && writtenOf(ground),
      // a picture with something in every point of it brings its own contrast
      pale: !ground && seen < wide * tall * 0.97 && light / seen > 0.62,
    };
  } catch {
    // a picture from another address that does not let itself be read: it is drawn whole
    return whole;
  }
}

const sipatGear = 'M21 2h6l1.3 5.1a17 17 0 0 1 4.2 1.7L37 6l5 5-2.8 4.5a17 17 0 0 1 1.7 4.2L46 21v6l-5.1 1.3a17 17 0 0 1-1.7 4.2L42 37l-5 5-4.5-2.8a17 17 0 0 1-4.2 1.7L27 46h-6l-1.3-5.1a17 17 0 0 1-4.2-1.7L11 42l-5-5 2.8-4.5a17 17 0 0 1-1.7-4.2L2 27v-6l5.1-1.3a17 17 0 0 1 1.7-4.2L6 11l5-5 4.5 2.8a17 17 0 0 1 4.2-1.7z';
const sipatCross = 'M21.5 13h5v8.5H35v5h-8.5V35h-5v-8.5H13v-5h8.5z';

/** The mark of SIPAT Online (the one of public/favicon.svg), for the company that has no logo of its own. */
function drawSipatMark(context: CanvasRenderingContext2D, left: number, top: number, size: number) {
  context.save();
  context.translate(left, top);
  context.scale(size / 48, size / 48);
  const green = context.createLinearGradient(5, 5, 43, 43);
  green.addColorStop(0, sipatMark.light);
  green.addColorStop(1, sipatMark.dark);
  context.fillStyle = green;
  context.fill(new Path2D(sipatGear));
  context.fillStyle = colors.white;
  context.beginPath();
  context.arc(24, 24, 13, 0, Math.PI * 2);
  context.fill();
  context.fillStyle = sipatMark.cross;
  context.fill(new Path2D(sipatCross));
  context.restore();
}

/** A shade of the colour dark enough for a light logo to be read on it. */
function backing(color: string): string {
  let light = lightOf(color);
  while (brightness(light[0], light[1], light[2]) > 0.16) light = light.map(value => value * 0.85);
  return colorOf(light);
}

/**
 * The picture that goes on a patch of the character: on the hard hat and on the chest, a sticker cut around the logo; on
 * the badge the logo alone (the card is already there, white). `shape` is how many times wider than tall the patch is. A
 * light logo, made to be seen on something dark, gets a dark shade of the company's colour behind it; one that brings its
 * own background is seen on it.
 */
export function logoPatch(logo: Logo | null, kind: 'sticker' | 'card', shape: number, brand: BuddyBrand): HTMLCanvasElement {
  const canvas = document.createElement('canvas');
  canvas.width = 512;
  canvas.height = Math.max(64, Math.round(512 / shape));
  const context = canvas.getContext('2d');
  if (!context) return canvas;
  const { width: wide, height: tall } = canvas;
  const found = logo ? readLogo(logo) : null;
  // the clear part of the picture is almost-clear white, not clear black: seen small, its edges would come out dark
  context.fillStyle = 'rgb(255 255 255 / 0.4%)';
  context.fillRect(0, 0, wide, tall);
  const ground = found?.ground ?? (found?.pale ? backing(brand.primary) : null);
  const edge = tall * (kind === 'sticker' ? 0.13 : ground ? 0.1 : 0.02);
  const mark = found ?? { left: 0, top: 0, wide: 1, tall: 1 };
  const fit = Math.min((wide - 2 * edge) / mark.wide, (tall - 2 * edge) / mark.tall);
  const drawn = { wide: mark.wide * fit, tall: mark.tall * fit };
  const left = (wide - drawn.wide) / 2, top = (tall - drawn.tall) / 2;
  if (ground || kind === 'sticker') {
    const around: [number, number, number, number] = [left - edge, top - edge, drawn.wide + 2 * edge, drawn.tall + 2 * edge];
    context.fillStyle = ground ?? colors.white;
    context.beginPath();
    // an older browser has no rounded rectangle: there the sticker has square corners
    if (typeof context.roundRect === 'function') context.roundRect(...around, Math.min(around[2], around[3]) * 0.18); else context.rect(...around);
    context.fill();
  }
  if (logo && found) {
    context.imageSmoothingQuality = 'high';
    context.drawImage(logo, found.left, found.top, found.wide, found.tall, left, top, drawn.wide, drawn.tall);
  } else drawSipatMark(context, left, top, drawn.wide);
  return canvas;
}
