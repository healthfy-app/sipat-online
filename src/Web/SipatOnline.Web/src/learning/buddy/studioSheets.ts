// The canvases and palettes the studio draws its passes with.

import { CanvasTexture, NearestFilter, NoColorSpace, SRGBColorSpace } from 'three';
import { colors } from '@/ui/colors';
import { pixelsOf } from './picture';
import { trialLogoColors } from './studioColors';

export function sheet(wide: number, tall = wide) {
  const canvas = document.createElement('canvas');
  canvas.width = wide;
  canvas.height = tall;
  const context = canvas.getContext('2d', { willReadFrequently: true });
  if (!context) throw new Error('This browser gives no canvas.');
  return { canvas, context };
}

/** A picture for the studio's own passes: read exactly at the point asked, never between two. */
export function exact(canvas: HTMLCanvasElement, numbers = false) {
  const texture = new CanvasTexture(canvas);
  texture.flipY = false;
  texture.colorSpace = numbers ? NoColorSpace : SRGBColorSpace;
  texture.magFilter = NearestFilter;
  texture.minFilter = NearestFilter;
  texture.generateMipmaps = false;
  return texture;
}

export type Cell = [number, number];
export const boxOf = (canvas: { width: number; height: number }, [column, row]: Cell) =>
  [(column * canvas.width) / 8, (row * canvas.height) / 4, canvas.width / 8, canvas.height / 4] as const;

/** The palette of the file, four times as large (between its points, as the 3D reads it), with nothing in the cells left out. */
export function without(palette: HTMLImageElement, left: Cell[]) {
  const { canvas, context } = sheet(palette.naturalWidth * 4, palette.naturalHeight * 4);
  context.imageSmoothingEnabled = true;
  context.imageSmoothingQuality = 'low';
  context.drawImage(palette, 0, 0, canvas.width, canvas.height);
  for (const cell of left) context.clearRect(...boxOf(canvas, cell));
  return canvas;
}

/** A palette with one cell alone, in one flat colour; with no cell, a palette with nothing at all. */
export function only(cell: Cell | null, fill: string = colors.black) {
  const { canvas, context } = sheet(8, 4);
  if (cell) { context.fillStyle = fill; context.fillRect(cell[0], cell[1], 1, 1); }
  return canvas;
}

/** Each point of a picture saying where in it it is: across in the red, down in the green. */
export function places(context: CanvasRenderingContext2D, left: number, top: number, wide: number, tall: number) {
  const picture = context.createImageData(wide, tall);
  for (let down = 0; down < tall; down += 1) for (let across = 0; across < wide; across += 1) {
    const at = (down * wide + across) * 4;
    picture.data[at] = Math.round((255 * (across + 0.5)) / wide);
    picture.data[at + 1] = Math.round((255 * (down + 0.5)) / tall);
    picture.data[at + 3] = 255;
  }
  context.putImageData(picture, left, top);
}

/** A palette with one cell alone, its points saying where in the cell they are. */
export function whereIn(cell: Cell) {
  const { canvas, context } = sheet(1024);
  const [left, top, wide, tall] = boxOf(canvas, cell);
  places(context, left, top, wide, tall);
  return canvas;
}

/** The cells of a uniform that change from one look to another: the company's, and the ones that are not the same in every tone. */
export function changing(palettes: HTMLImageElement[], company: Cell[]): Cell[] {
  const points = palettes.map(palette => pixelsOf(palette, palette.naturalWidth, palette.naturalHeight));
  const cells: Cell[] = [];
  for (let row = 0; row < 4; row += 1) for (let column = 0; column < 8; column += 1) {
    const first = points[0];
    if (!first) throw new Error('A palette could not be read.');
    const [left, top, wide, tall] = boxOf(first, [column, row]);
    const differs = points.some(other => {
      if (!other) throw new Error('A palette could not be read.');
      for (let y = top; y < top + tall; y += 1) for (let x = left; x < left + wide; x += 1) {
        const at = (y * first.width + x) * 4;
        if (other.data[at] !== first.data[at] || other.data[at + 1] !== first.data[at + 1] || other.data[at + 2] !== first.data[at + 2]) return true;
      }
      return false;
    });
    if (differs || company.some(cell => cell[0] === column && cell[1] === row)) cells.push([column, row]);
  }
  return cells;
}

/** A logo to try the patches with: letters and shapes with clear margins around, as a company would send. */
export async function trialLogo() {
  const { canvas, context } = sheet(520, 260);
  context.fillStyle = trialLogoColors.circle;
  context.beginPath();
  context.arc(150, 130, 70, 0, Math.PI * 2);
  context.fill();
  context.fillStyle = trialLogoColors.bar;
  context.fillRect(240, 70, 60, 120);
  context.fillStyle = trialLogoColors.letters;
  context.font = 'bold 96px sans-serif';
  context.textBaseline = 'middle';
  context.fillText('AB', 310, 134);
  const picture = new Image();
  picture.src = canvas.toDataURL('image/png');
  await picture.decode();
  return picture;
}
