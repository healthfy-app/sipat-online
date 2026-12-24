import { colors } from '@/ui/colors';

/**
 * A picture no larger than it is ever shown. A cover sent as it left the designer (4400 px wide) is downloaded
 * and decoded at that size by every phone that opens the list, to be drawn in a card of a few hundred pixels.
 * Before it is sent, a picture larger than `maxSide` on its longest side is drawn again at that size, whole
 * (nothing is cut), as WebP where the browser can write it and JPEG elsewhere. A picture already small enough,
 * one the browser cannot read, or one that would not come out lighter is sent exactly as it was chosen.
 */
export interface FitPictureOptions {
  /** Longest side kept, in pixels. A cover is never shown wider than this, even on a dense screen. */
  maxSide?: number;
  quality?: number;
  /** For the tests: how the file is read and how the smaller picture is written. */
  decode?: (file: Blob) => Promise<{ width: number; height: number; close?: () => void }>;
  encode?: (picture: unknown, width: number, height: number, type: string, quality: number) => Promise<Blob | null>;
}

const READABLE = /^image\/(png|jpeg|webp)$/;
const EXTENSION: Record<string, string> = { 'image/webp': 'webp', 'image/jpeg': 'jpg' };

async function drawSmaller(picture: unknown, width: number, height: number, type: string, quality: number): Promise<Blob | null> {
  const canvas = document.createElement('canvas');
  canvas.width = width;
  canvas.height = height;
  const context = canvas.getContext('2d');
  if (!context) return null;
  // JPEG has no transparency: a see-through picture gets a white ground instead of a black one
  if (type === 'image/jpeg') { context.fillStyle = colors.white; context.fillRect(0, 0, width, height); }
  context.imageSmoothingQuality = 'high';
  context.drawImage(picture as CanvasImageSource, 0, 0, width, height);
  return new Promise(resolve => canvas.toBlob(resolve, type, quality));
}

export async function fitPicture(file: File, options: FitPictureOptions = {}): Promise<File> {
  const maxSide = options.maxSide ?? 1600;
  const quality = options.quality ?? 0.86;
  const decode = options.decode ?? (typeof createImageBitmap === 'function' ? (blob: Blob) => createImageBitmap(blob) : null);
  const encode = options.encode ?? drawSmaller;
  if (!decode || !READABLE.test(file.type)) return file;
  try {
    const picture = await decode(file);
    try {
      const longest = Math.max(picture.width, picture.height);
      if (!(longest > maxSide)) return file;
      const scale = maxSide / longest;
      const width = Math.max(1, Math.round(picture.width * scale));
      const height = Math.max(1, Math.round(picture.height * scale));
      // a browser that cannot write WebP answers with another type (Safari gives a PNG): JPEG then
      let smaller = await encode(picture, width, height, 'image/webp', quality);
      if (smaller?.type !== 'image/webp') smaller = await encode(picture, width, height, 'image/jpeg', quality);
      if (!smaller || !EXTENSION[smaller.type] || smaller.size >= file.size) return file;
      const name = `${file.name.replace(/\.[^.]*$/, '') || 'capa'}.${EXTENSION[smaller.type]}`;
      return new File([smaller], name, { type: smaller.type, lastModified: file.lastModified });
    } finally {
      picture.close?.();
    }
  } catch {
    // a picture the browser could not read or draw goes as it is: the server says what is wrong with it, if anything
    return file;
  }
}
