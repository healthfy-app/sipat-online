import type { BuddyBrand } from '@/branding';
import { colors } from '@/ui/colors';
import { sipatMark } from './buddyColors';
import type { BuddyPaint } from './catalog';

/**
 * What a company puts on the characters of its people, drawn when a character is shown: its colours on the uniform and
 * its logo on the hard hat and on the badge. No file of the library is of any company: the palette says which of its
 * cells are the uniform, the parts say where the logo goes, and what fills them comes from the company at that moment.
 * A company that changes its logo or its colour changes every character at once. The hair a person chose apart from
 * the tone of the skin is put on the palette in the same way.
 */

const toLight = (value: number) => { const c = value / 255; return c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4; };
const fromLight = (value: number) => Math.round(255 * Math.max(0, Math.min(1, value <= 0.0031308 ? value * 12.92 : 1.055 * value ** (1 / 2.4) - 0.055)));
const brightness = (red: number, green: number, blue: number) => red * 0.2126 + green * 0.7152 + blue * 0.0722;
const lightOf = (color: string) => [1, 3, 5].map(at => toLight(parseInt(color.slice(at, at + 2), 16)));

/**
 * A colour as cloth takes it. A uniform of pure white or pure black would lose the folds and the shadows that give the
 * character its shape, so the lightest and the darkest colours are brought a little in.
 */
function cloth(color: string): number[] {
  const light = lightOf(color);
  const bright = brightness(light[0], light[1], light[2]);
  if (bright > 0.7) return light.map(value => value * (0.7 / bright));
  if (bright < 0.012) return light.map(value => value + 0.012 - bright);
  return light;
}

type Palette = CanvasImageSource & { width: number; height: number };

/**
 * The palette a character wears, from the one of its uniform and tone. Each cell of a palette is a soft gradient,
 * lighter at one end. The hair that is not the one of the tone comes whole from the palette that has it (`hair`); and
 * of a company, a cell of the uniform keeps its gradient and changes only its colour.
 */
export function paintPalette(picture: Palette, paint: BuddyPaint, brand: BuddyBrand | null, hair?: Palette | null): HTMLCanvasElement {
  const canvas = document.createElement('canvas');
  canvas.width = picture.width;
  canvas.height = picture.height;
  const context = canvas.getContext('2d', { willReadFrequently: true });
  if (!context) return canvas;
  context.drawImage(picture, 0, 0);
  const wide = canvas.width / 8, tall = canvas.height / 4;
  if (hair) {
    const fromWide = hair.width / 8, fromTall = hair.height / 4;
    for (const [column, row] of paint.hair) context.drawImage(hair, column * fromWide, row * fromTall, fromWide, fromTall, column * wide, row * tall, wide, tall);
  }
  if (!brand) return canvas;
  const dye = (cells: [number, number][], color: string) => {
    const tint = cloth(color);
    for (const [column, row] of cells) {
      const cell = context.getImageData(column * wide, row * tall, wide, tall);
      const lights = new Float32Array(cell.data.length / 4);
      let mean = 0;
      for (let pixel = 0; pixel < lights.length; pixel += 1) {
        lights[pixel] = brightness(toLight(cell.data[pixel * 4]), toLight(cell.data[pixel * 4 + 1]), toLight(cell.data[pixel * 4 + 2]));
        mean += lights[pixel] / lights.length;
      }
      for (let pixel = 0; pixel < lights.length; pixel += 1) {
        const much = mean > 0 ? lights[pixel] / mean : 1;
        for (let channel = 0; channel < 3; channel += 1) cell.data[pixel * 4 + channel] = fromLight(tint[channel] * much);
      }
      context.putImageData(cell, column * wide, row * tall);
    }
  };
  dye(paint.primary, brand.primary);
  dye(paint.accent, brand.accent);
  return canvas;
}

/** The logo of the company, ready to be drawn; null when it has none, or when its file does not come. */
export function loadLogo(address: string | null): Promise<HTMLImageElement | null> {
  if (!address) return Promise.resolve(null);
  return new Promise(resolve => {
    const picture = new Image();
    // a logo kept somewhere else has to say it may be drawn here; the company's own, from this very address, always may
    if (/^https?:/i.test(address) && !address.startsWith(window.location.origin)) picture.crossOrigin = 'anonymous';
    picture.decoding = 'async';
    picture.onload = () => resolve(picture.naturalWidth > 0 && picture.naturalHeight > 0 ? picture : null);
    picture.onerror = () => resolve(null);
    picture.src = address;
  });
}

/** Where the logo really is in its picture, without the empty margins around it, and whether it is a light one. */
function readLogo(picture: HTMLImageElement) {
  const whole = { left: 0, top: 0, wide: picture.naturalWidth, tall: picture.naturalHeight, pale: false };
  const scale = Math.min(1, 160 / Math.max(picture.naturalWidth, picture.naturalHeight));
  const probe = document.createElement('canvas');
  probe.width = Math.max(1, Math.round(picture.naturalWidth * scale));
  probe.height = Math.max(1, Math.round(picture.naturalHeight * scale));
  const context = probe.getContext('2d', { willReadFrequently: true });
  if (!context) return whole;
  try {
    context.drawImage(picture, 0, 0, probe.width, probe.height);
    const { data } = context.getImageData(0, 0, probe.width, probe.height);
    let left = probe.width, right = -1, top = probe.height, bottom = -1, light = 0, seen = 0;
    for (let y = 0; y < probe.height; y += 1) for (let x = 0; x < probe.width; x += 1) {
      const at = (y * probe.width + x) * 4;
      if (data[at + 3] < 24) continue;
      left = Math.min(left, x); right = Math.max(right, x); top = Math.min(top, y); bottom = Math.max(bottom, y);
      const weight = data[at + 3] / 255;
      light += brightness(toLight(data[at]), toLight(data[at + 1]), toLight(data[at + 2])) * weight;
      seen += weight;
    }
    if (right < left || !seen) return whole;
    // a picture with no clear part is a logo on its own background: it is taken whole, and it brings its own contrast
    const clear = seen < probe.width * probe.height * 0.97;
    return {
      left: left / scale, top: top / scale, wide: (right - left + 1) / scale, tall: (bottom - top + 1) / scale,
      pale: clear && light / seen > 0.62,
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
  return `rgb(${light.map(fromLight).join(' ')})`;
}

/**
 * The picture that goes on a patch of the character: on the hard hat a sticker with the logo on it, on the badge the
 * logo alone (the card is already there, white). `shape` is how many times wider than tall the patch is. A light logo,
 * made to be seen on something dark, gets a dark shade of the company's colour behind it.
 */
export function logoPatch(picture: HTMLImageElement | null, kind: 'sticker' | 'card', shape: number, brand: BuddyBrand): HTMLCanvasElement {
  const canvas = document.createElement('canvas');
  canvas.width = 512;
  canvas.height = Math.max(64, Math.round(512 / shape));
  const context = canvas.getContext('2d');
  if (!context) return canvas;
  const { width: wide, height: tall } = canvas;
  const found = picture ? readLogo(picture) : null;
  // the clear part of the picture is almost-clear white, not clear black: seen small, its edges would come out dark
  context.fillStyle = 'rgb(255 255 255 / 0.4%)';
  context.fillRect(0, 0, wide, tall);
  const round = tall * (kind === 'sticker' ? 0.16 : 0.1);
  if (kind === 'sticker' || found?.pale) {
    context.fillStyle = found?.pale ? backing(brand.primary) : colors.white;
    context.beginPath();
    // an older browser has no rounded rectangle: there the sticker has square corners
    if (typeof context.roundRect === 'function') context.roundRect(0, 0, wide, tall, round); else context.rect(0, 0, wide, tall);
    context.fill();
  }
  const edge = tall * (kind === 'sticker' ? 0.13 : found?.pale ? 0.1 : 0.02);
  const room = { wide: wide - 2 * edge, tall: tall - 2 * edge };
  if (picture && found) {
    const fit = Math.min(room.wide / found.wide, room.tall / found.tall);
    context.imageSmoothingQuality = 'high';
    context.drawImage(picture, found.left, found.top, found.wide, found.tall,
      (wide - found.wide * fit) / 2, (tall - found.tall * fit) / 2, found.wide * fit, found.tall * fit);
  } else {
    const size = Math.min(room.wide, room.tall);
    drawSipatMark(context, (wide - size) / 2, (tall - size) / 2, size);
  }
  return canvas;
}
