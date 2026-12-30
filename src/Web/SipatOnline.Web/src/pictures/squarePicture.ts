import { colors } from '@/ui/colors';

const READABLE = /^image\/(png|jpeg|webp)$/;
const EXTENSION: Record<string, string> = { 'image/webp': 'webp', 'image/jpeg': 'jpg' };

function drawSquare(picture: ImageBitmap, side: number, type: string): Promise<Blob | null> {
  const canvas = document.createElement('canvas');
  canvas.width = side;
  canvas.height = side;
  const context = canvas.getContext('2d');
  if (!context) return Promise.resolve(null);
  // a see-through picture gets the white of the card it goes on
  context.fillStyle = colors.white;
  context.fillRect(0, 0, side, side);
  context.imageSmoothingQuality = 'high';
  const cut = Math.min(picture.width, picture.height);
  context.drawImage(picture, (picture.width - cut) / 2, (picture.height - cut) / 2, cut, cut, 0, 0, side, side);
  return new Promise(resolve => canvas.toBlob(resolve, type, 0.86));
}

/**
 * The middle square of a picture, no larger than `side`: what a card shows of it, and what who sends it sees before
 * saving. As WebP where the browser can write it and JPEG elsewhere. A picture the browser cannot read goes as it is,
 * for the server to say what is wrong with it.
 */
export async function squarePicture(file: File, side = 480): Promise<File> {
  if (typeof createImageBitmap !== 'function' || !READABLE.test(file.type)) return file;
  try {
    // a photo taken with the phone lying down says so in the file: it is drawn standing
    const picture = await createImageBitmap(file, { imageOrientation: 'from-image' });
    try {
      const size = Math.min(side, picture.width, picture.height);
      // a browser that cannot write WebP answers with another type (Safari gives a PNG): JPEG then
      let square = await drawSquare(picture, size, 'image/webp');
      if (square?.type !== 'image/webp') square = await drawSquare(picture, size, 'image/jpeg');
      if (!square || !EXTENSION[square.type]) return file;
      return new File([square], `carta.${EXTENSION[square.type]}`, { type: square.type, lastModified: file.lastModified });
    } finally {
      picture.close();
    }
  } catch {
    return file;
  }
}
