import { insist } from '@/lib/insist';
import { keptDrawing } from '../device';

/** The logo of the company as points, always in the same size: a drawing (svg) has no points of its own to be cut from. */
export type Logo = HTMLCanvasElement;
const across = 1024;

function pointsOf(picture: HTMLImageElement): Logo | null {
  const canvas = document.createElement('canvas');
  const context = canvas.getContext('2d', keptDrawing);
  const scale = across / Math.max(picture.naturalWidth, picture.naturalHeight);
  if (!context || !Number.isFinite(scale)) return null;
  canvas.width = Math.max(1, Math.round(picture.naturalWidth * scale));
  canvas.height = Math.max(1, Math.round(picture.naturalHeight * scale));
  context.imageSmoothingQuality = 'high';
  context.drawImage(picture, 0, 0, canvas.width, canvas.height);
  return canvas;
}

const pictureAt = (address: string) => new Promise<HTMLImageElement>((resolve, reject) => {
  const picture = new Image();
  // a logo kept somewhere else has to say it may be drawn here; the company's own, from this very address, always may
  if (/^https?:/i.test(address) && !address.startsWith(window.location.origin)) picture.crossOrigin = 'anonymous';
  picture.decoding = 'async';
  picture.onload = () => resolve(picture);
  picture.onerror = () => reject(new Error('The logo did not come.'));
  picture.src = address;
});

/** The character waits for the logo: it is asked for once more, and one that does not come is let be for a while. */
const between = [1_000];
const letBe = 30_000;
const logos = new Map<string, Promise<Logo | null>>();

/** The logo of the company, ready to be drawn; null when it has none, or when its file does not come. */
export function loadLogo(address: string | null): Promise<Logo | null> {
  if (!address) return Promise.resolve(null);
  const known = logos.get(address);
  if (known) return known;
  const coming = insist(() => pictureAt(address), between).then(pointsOf, () => {
    window.setTimeout(() => logos.delete(address), letBe);
    return null;
  });
  logos.set(address, coming);
  return coming;
}
