/** The side, in pixels, of the picture as it is sent: the same of "Meu perfil". */
export const PICTURE_SIDE = 512;
export const MAX_ZOOM = 3;

/** Where the picture sits under the circle: the zoom over the smallest that covers it, and the centre, in picture pixels. */
export interface Framing { zoom: number; x: number; y: number }
export interface Size { width: number; height: number }

/** How many picture pixels the circle shows across. */
const across = (picture: Size, zoom: number) => Math.min(picture.width, picture.height) / zoom;

/** The framing a picture starts with: whole width of it, a little above the middle when it is standing, where a face is. */
export const firstFraming = (picture: Size): Framing => keepInside(picture, { zoom: 1, x: picture.width / 2, y: picture.height > picture.width ? picture.height * 0.45 : picture.height / 2 });

/** The circle never leaves the picture: no empty corner, however it is dragged or brought closer. */
export function keepInside(picture: Size, framing: Framing): Framing {
  const zoom = Math.min(MAX_ZOOM, Math.max(1, framing.zoom));
  const half = across(picture, zoom) / 2;
  const between = (value: number, end: number) => Math.min(end - half, Math.max(half, value));
  return { zoom, x: between(framing.x, picture.width), y: between(framing.y, picture.height) };
}

/** Dragged by that many pixels of a circle `shown` pixels wide. */
export function dragged(picture: Size, framing: Framing, dx: number, dy: number, shown: number): Framing {
  const scale = across(picture, framing.zoom) / shown;
  return keepInside(picture, { ...framing, x: framing.x - dx * scale, y: framing.y - dy * scale });
}

/** The part of the picture inside the circle. */
export function framed(picture: Size, framing: Framing): { left: number; top: number; side: number } {
  const side = across(picture, framing.zoom);
  return { left: framing.x - side / 2, top: framing.y - side / 2, side };
}

/** How the whole picture is laid under a circle `shown` pixels wide, so that the framed part fills it. */
export function layout(picture: Size, framing: Framing, shown: number): { width: number; height: number; left: number; top: number } {
  const { left, top, side } = framed(picture, framing);
  const scale = shown / side;
  return { width: picture.width * scale, height: picture.height * scale, left: -left * scale, top: -top * scale };
}

export interface ChosenPicture extends Size { bitmap: ImageBitmap; address: string }

/** Reads a picture from the phone or the computer, upright. One too big to decode whole comes smaller. */
export async function readPicture(file: Blob): Promise<ChosenPicture> {
  const refused = new Error('Não foi possível ler essa imagem. Escolha uma foto em JPG ou PNG.');
  const bitmap = await createImageBitmap(file, { imageOrientation: 'from-image' }).catch(() => { throw refused; });
  if (Math.min(bitmap.width, bitmap.height) < 64) { bitmap.close(); throw new Error('Essa imagem é pequena demais. Escolha outra.'); }
  // drawn again once, at a size a phone moves smoothly under the finger
  const scale = Math.min(1, 1600 / Math.max(bitmap.width, bitmap.height));
  const canvas = document.createElement('canvas');
  canvas.width = Math.round(bitmap.width * scale);
  canvas.height = Math.round(bitmap.height * scale);
  const context = canvas.getContext('2d');
  if (!context) { bitmap.close(); throw refused; }
  context.drawImage(bitmap, 0, 0, canvas.width, canvas.height);
  bitmap.close();
  const address = canvas.toDataURL('image/jpeg', 0.9);
  return { bitmap: await createImageBitmap(canvas), address, width: canvas.width, height: canvas.height };
}

/**
 * The framed part as the picture that is sent: 512 px, drawn again as a JPEG, so nothing the camera wrote in the file
 * (place, date, phone) goes with it.
 */
export function drawFramed(picture: ChosenPicture, framing: Framing): string {
  const { left, top, side } = framed(picture, framing);
  const canvas = document.createElement('canvas');
  canvas.width = PICTURE_SIDE;
  canvas.height = PICTURE_SIDE;
  const context = canvas.getContext('2d');
  if (!context) throw new Error('Não foi possível preparar a foto neste navegador.');
  context.imageSmoothingQuality = 'high';
  context.drawImage(picture.bitmap, left, top, side, side, 0, 0, PICTURE_SIDE, PICTURE_SIDE);
  return canvas.toDataURL('image/jpeg', 0.86);
}
