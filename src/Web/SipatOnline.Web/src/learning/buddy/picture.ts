import type { BuddyBrand } from '@/branding';
import { loadLogo, logoPatch, paintPalette } from './brand';
import { partsOf, pictureOf, shots, type BuddyShot } from './catalog';

/**
 * The picture of a character, painted here from what the studio took of its 3D (studio.ts).
 *
 * A picture is not kept of every look, with every company's colours: it is kept of a shape (a head in a uniform), and
 * what changes from one person to another is painted when the picture is shown, from the very palette the 3D wears: the
 * tone of the skin, the hair, the company's colours on the uniform and its logo on the hard hat or on the badge.
 * So the picture and the 3D are the same character to the eye, and a new tone or a new company costs no file.
 *
 * What the studio leaves, for each shape and shot:
 *
 *   <shape>-<shot>.png        what never changes, as the screen shows it, with nothing where the rest goes
 *   <shape>-<shot>-luz.png    for each part that changes (a cell of the palette, or the patch of the logo), three tiles
 *                             side by side: the light on it painted mid grey, the shine alone (painted black), and where
 *                             on the cell or on the patch each point takes its colour from
 *
 * With the colour of a point (from the palette or the logo), its light is the shine plus what the grey shows over the
 * shine, as many times as the colour is of that grey; and the screen's own curve (toneOf) turns light into what is seen.
 */

/** how much light the screen lets through: the 3D is drawn with it (character.ts) and the pictures are painted with it */
export const exposure = 0.95;
/** the grey the studio paints a part with to see the light on it (a value of the screen, 0 to 255) */
export const grey = 188;

/** where a tile is in the picture (left, top, width, height) and where its three versions start in the light's file */
export type PictureTile = [left: number, top: number, wide: number, tall: number, x: number, y: number];
export interface PictureRegion {
  /** a cell of the palette (column, row)... */
  cell?: [number, number];
  /** ...or a patch of the logo, and how many times wider than tall it is */
  logo?: 'sticker' | 'card';
  shape?: number;
  tiles: PictureTile[];
}
export interface PictureManifest { shapes: Record<string, Partial<Record<BuddyShot, PictureRegion[]>>> }
export interface Pixels { data: Uint8ClampedArray | Uint8Array; width: number; height: number }

const toLight = Float32Array.from({ length: 256 }, (_, value) => { const c = value / 255; return c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4; });
// from light to the screen, by the square root of the light: evenly fine for the eye, and no power to raise for each point
const steps = 4096;
const toScreen = Float32Array.from({ length: steps + 1 }, (_, index) => {
  const light = (index / steps) ** 2;
  return 255 * (light <= 0.0031308 ? light * 12.92 : 1.055 * light ** 0.41666 - 0.055);
});
const fit = (v: number) => (v * (v + 0.0245786) - 0.000090537) / (v * (0.983729 * v + 0.4329510) + 0.238081);
const seen = new Float32Array(3);
const screenOf = (light: number) => toScreen[(Math.sqrt(light < 0 ? 0 : light > 1 ? 1 : light) * steps + 0.5) | 0];

/**
 * Light as the screen shows it, in `seen` (0 to 255): the very curve the 3D is drawn with (the ACES filmic of three.js,
 * then the colours of the screen), done by hand.
 */
export function toneOf(red: number, green: number, blue: number) {
  const r = red * (exposure / 0.6), g = green * (exposure / 0.6), b = blue * (exposure / 0.6);
  const x = fit(0.59719 * r + 0.35458 * g + 0.04823 * b), y = fit(0.07600 * r + 0.90834 * g + 0.01566 * b), z = fit(0.02840 * r + 0.13383 * g + 0.83777 * b);
  seen[0] = screenOf(1.60475 * x - 0.53108 * y - 0.07367 * z);
  seen[1] = screenOf(-0.10208 * x + 1.10813 * y - 0.00605 * z);
  seen[2] = screenOf(-0.00327 * x - 0.07276 * y + 1.07602 * z);
  return seen;
}

/** The piece of a picture a part takes its colours from: a cell of the palette, or the whole patch of the logo. */
interface Source { picture: Pixels; patch: boolean; left: number; top: number; wide: number; tall: number; right: number; bottom: number }

const taken = new Float32Array(4);
/** The colour (as light) and the cover of a picture at a point, between its four nearest: as the 3D reads a texture. */
function take({ picture, left, top, right, bottom }: Source, x: number, y: number) {
  const fx = Math.min(Math.max(x - 0.5, left), right), fy = Math.min(Math.max(y - 0.5, top), bottom);
  const x0 = Math.floor(fx), y0 = Math.floor(fy), x1 = Math.min(x0 + 1, right), y1 = Math.min(y0 + 1, bottom);
  const across = fx - x0, down = fy - y0;
  const { data, width } = picture;
  const a = (y0 * width + x0) * 4, b = (y0 * width + x1) * 4, c = (y1 * width + x0) * 4, d = (y1 * width + x1) * 4;
  const wa = (1 - across) * (1 - down), wb = across * (1 - down), wc = (1 - across) * down, wd = across * down;
  taken[0] = toLight[data[a]] * wa + toLight[data[b]] * wb + toLight[data[c]] * wc + toLight[data[d]] * wd;
  taken[1] = toLight[data[a + 1]] * wa + toLight[data[b + 1]] * wb + toLight[data[c + 1]] * wc + toLight[data[d + 1]] * wd;
  taken[2] = toLight[data[a + 2]] * wa + toLight[data[b + 2]] * wb + toLight[data[c + 2]] * wc + toLight[data[d + 2]] * wd;
  taken[3] = (data[a + 3] * wa + data[b + 3] * wb + data[c + 3] * wc + data[d + 3] * wd) / 255;
  return taken;
}

type PatchOf = (kind: 'sticker' | 'card', shape: number, wide: number) => Pixels | null;
/** The picture being painted: the colours summed so far, and the light the studio saw on each part. */
interface Painting { sum: Float32Array; width: number; light: Pixels }

const shade = 1 / toLight[grey];

/** What never changes, as colours summed the way the screen sums them: each already times how much of the point it covers. */
function summed(base: Pixels): Float32Array {
  const sum = new Float32Array(base.width * base.height * 4);
  for (let at = 0; at < sum.length; at += 4) {
    const cover = base.data[at + 3] / 255;
    sum[at] = base.data[at] * cover;
    sum[at + 1] = base.data[at + 1] * cover;
    sum[at + 2] = base.data[at + 2] * cover;
    sum[at + 3] = base.data[at + 3];
  }
  return sum;
}

/** Where a part takes its colours from; null for a patch there is no logo for. */
function sourceOf(region: PictureRegion, palette: Pixels, patchOf: PatchOf): Source | null {
  const patch = region.logo ? patchOf(region.logo, region.shape ?? 1.6, Math.max(...region.tiles.map(tile => tile[2]))) : null;
  if (region.logo && !patch) return null;
  const cellWide = palette.width / 8, cellTall = palette.height / 4;
  const [column, row] = region.cell ?? [0, 0];
  const left = patch ? 0 : column * cellWide, top = patch ? 0 : row * cellTall;
  const wide = patch ? patch.width : cellWide, tall = patch ? patch.height : cellTall;
  return { picture: patch ?? palette, patch: !!patch, left, top, wide, tall, right: left + wide - 1, bottom: top + tall - 1 };
}

/** One tile of a part over the picture: the colour of each point, under the light the studio saw on it. */
function paintTile({ sum, width, light }: Painting, [tileLeft, tileTop, tileWide, tileTall, x, y]: PictureTile, source: Source) {
  for (let down = 0; down < tileTall; down += 1) for (let across = 0; across < tileWide; across += 1) {
    const lit = ((y + down) * light.width + x + across) * 4, shine = lit + tileWide * 4, where = shine + tileWide * 4;
    const cover = light.data[lit + 3] / 255;
    if (!cover) continue;
    const colour = take(source, source.left + (light.data[where] / 255) * source.wide, source.top + (light.data[where + 1] / 255) * source.tall);
    const share = cover * (source.patch ? colour[3] : 1);
    if (share <= 0) continue;
    const s0 = toLight[light.data[shine]], s1 = toLight[light.data[shine + 1]], s2 = toLight[light.data[shine + 2]];
    const shown = toneOf(
      s0 + Math.max(0, toLight[light.data[lit]] - s0) * shade * colour[0],
      s1 + Math.max(0, toLight[light.data[lit + 1]] - s1) * shade * colour[1],
      s2 + Math.max(0, toLight[light.data[lit + 2]] - s2) * shade * colour[2]);
    const at = ((tileTop + down) * width + tileLeft + across) * 4;
    // a cell fills what was left empty for it; a patch covers what is already there
    const kept = source.patch ? 1 - share : 1;
    sum[at] = sum[at] * kept + shown[0] * share;
    sum[at + 1] = sum[at + 1] * kept + shown[1] * share;
    sum[at + 2] = sum[at + 2] * kept + shown[2] * share;
    sum[at + 3] = sum[at + 3] * kept + 255 * share;
  }
}

/** The colours alone again, as a picture holds them. */
function pictureFrom(sum: Float32Array, width: number, height: number): ImageData {
  const picture = new ImageData(width, height);
  for (let at = 0; at < sum.length; at += 4) {
    const cover = Math.min(255, sum[at + 3]);
    if (cover < 0.5) continue;
    picture.data[at] = (sum[at] * 255) / cover;
    picture.data[at + 1] = (sum[at + 1] * 255) / cover;
    picture.data[at + 2] = (sum[at + 2] * 255) / cover;
    picture.data[at + 3] = cover;
  }
  return picture;
}

/**
 * The picture of a character: what never changes, with every part that changes painted over it. `palette` is the one
 * the 3D would wear (8 by 4 cells), already in the company's colours; `patchOf` gives the logo as it goes on a patch,
 * about `wide` points across.
 */
export function paintPicture(base: Pixels, light: Pixels, regions: PictureRegion[], palette: Pixels, patchOf: PatchOf): ImageData {
  const { width, height } = base;
  const painting: Painting = { sum: summed(base), width, light };
  // the cells first: a patch lies over what is under it
  for (const region of [...regions].sort((first, second) => Number(!!first.logo) - Number(!!second.logo))) {
    const source = sourceOf(region, palette, patchOf);
    if (source) for (const tile of region.tiles) paintTile(painting, tile, source);
  }
  return pictureFrom(painting.sum, width, height);
}

/** A picture or a canvas as its points. */
export function pixelsOf(source: CanvasImageSource, wide: number, tall: number): Pixels | null {
  const canvas = document.createElement('canvas');
  canvas.width = Math.max(1, Math.round(wide));
  canvas.height = Math.max(1, Math.round(tall));
  const context = canvas.getContext('2d', { willReadFrequently: true });
  if (!context) return null;
  context.imageSmoothingQuality = 'high';
  context.drawImage(source, 0, 0, canvas.width, canvas.height);
  return context.getImageData(0, 0, canvas.width, canvas.height);
}

async function fetched(address: string): Promise<HTMLImageElement> {
  const picture = new Image();
  picture.decoding = 'async';
  picture.src = address;
  await picture.decode();
  return picture;
}

/** A few of the last ones asked for are kept: going back and forth between looks asks for nothing twice. */
function remember<Value>(room: number, forget?: (key: string, value: Value) => void) {
  const kept = new Map<string, Value>();
  return {
    get(key: string, make: () => Value): Value {
      const known = kept.get(key);
      if (known !== undefined) { kept.delete(key); kept.set(key, known); return known; }
      const made = make();
      kept.set(key, made);
      if (kept.size > room) {
        const oldest = kept.keys().next().value as string;
        forget?.(oldest, kept.get(oldest)!);
        kept.delete(oldest);
      }
      return made;
    },
    drop(key: string) { kept.delete(key); },
  };
}

let manifest: Promise<PictureManifest> | null = null;
const layers = remember<Promise<{ base: Pixels; light: Pixels } | null>>(8);
const palettes = remember<Promise<HTMLImageElement>>(12);
const logos = remember<Promise<HTMLImageElement | null>>(4);
const ready = new Map<string, string>();
const drawn = remember<Promise<string | null>>(48, (key, picture) => {
  ready.delete(key);
  void picture.then(address => { if (address) URL.revokeObjectURL(address); });
});

const keyOf = (slug: string, shot: BuddyShot, brand: BuddyBrand) => [slug, shot, brand.primary, brand.accent, brand.logo ?? ''].join('|');

/** The address of a picture already painted, for who cannot wait; null while it is not. */
export function paintedPicture(slug: string, shot: BuddyShot, brand: BuddyBrand): string | null {
  return ready.get(keyOf(slug, shot, brand)) ?? null;
}

/**
 * The picture of a look in a company's colours, as an address an image can show; null for a look with no picture, or
 * where the device does not paint it. Painted once: asked again, it is the same address.
 */
export function drawPicture(slug: string, shot: BuddyShot, brand: BuddyBrand): Promise<string | null> {
  const key = keyOf(slug, shot, brand);
  const picture = drawn.get(key, async () => {
    try {
      const files = pictureOf(slug, shot), parts = partsOf(slug);
      if (!files || !parts) return null;
      manifest ??= import('./portraits/retratos.json').then(file => file.default as unknown as PictureManifest);
      const regions = (await manifest).shapes[files.shape]?.[shot];
      if (!regions) return null;
      const [layer, palette, hair, logo] = await Promise.all([
        layers.get(`${files.shape}|${shot}`, async () => {
          const [base, light] = await Promise.all([fetched(files.base), fetched(files.light)]);
          const pair = { base: pixelsOf(base, base.naturalWidth, base.naturalHeight), light: pixelsOf(light, light.naturalWidth, light.naturalHeight) };
          return pair.base && pair.light ? { base: pair.base, light: pair.light } : null;
        }),
        palettes.get(parts.palette, () => fetched(parts.palette)),
        parts.hair ? palettes.get(parts.hair, () => fetched(parts.hair!)) : null,
        regions.some(region => region.logo) ? logos.get(brand.logo ?? '', () => loadLogo(brand.logo)) : null,
      ]);
      if (!layer || layer.base.width !== shots[shot].wide || layer.base.height !== shots[shot].tall) return null;
      const worn = paintPalette(palette, parts.paint, brand, hair);
      const colours = pixelsOf(worn, worn.width, worn.height);
      if (!colours) return null;
      const picture = paintPicture(layer.base, layer.light, regions, colours, (kind, shape, wide) => {
        const patch = logoPatch(logo, kind, shape, brand);
        // about twice as fine as it will be seen: finer than that, its small lines would flicker
        const across = Math.min(patch.width, Math.max(48, Math.round(wide * 2)));
        return pixelsOf(patch, across, (across * patch.height) / patch.width);
      });
      const canvas = document.createElement('canvas');
      canvas.width = picture.width;
      canvas.height = picture.height;
      canvas.getContext('2d')?.putImageData(picture, 0, 0);
      const file = await new Promise<Blob | null>(resolve => canvas.toBlob(resolve, 'image/png'));
      if (!file) return null;
      const address = URL.createObjectURL(file);
      ready.set(key, address);
      return address;
    } catch (reason) {
      // a file that did not come, or a device that does not paint: where the picture would be, there is none
      console.warn('Retrato do personagem não saiu.', reason);
      return null;
    }
  });
  // what did not come this time is asked for again the next
  void picture.then(address => { if (!address) { drawn.drop(key); layers.drop(`${pictureOf(slug, shot)?.shape}|${shot}`); } });
  return picture;
}
