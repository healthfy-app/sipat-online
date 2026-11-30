/** The side, in pixels, of the profile picture as it is sent. */
const SIDE = 512;

/**
 * A picture chosen from the phone or the computer as the profile picture: the middle square of it, 512 px, drawn
 * again as a JPEG. Drawing it again leaves behind what the camera wrote in the file (place, date, phone).
 */
export async function profilePictureBase64(file: File): Promise<string> {
  const image = await createImageBitmap(file, { imageOrientation: 'from-image' })
    .catch(() => { throw new Error('Não foi possível ler essa imagem. Escolha uma foto em JPG ou PNG.'); });
  try {
    const side = Math.min(image.width, image.height);
    const canvas = document.createElement('canvas');
    canvas.width = SIDE;
    canvas.height = SIDE;
    const context = canvas.getContext('2d');
    if (!context) throw new Error('Não foi possível preparar a foto neste navegador.');
    context.drawImage(image, (image.width - side) / 2, (image.height - side) / 2, side, side, 0, 0, SIDE, SIDE);
    const blob = await new Promise<Blob | null>(resolve => canvas.toBlob(resolve, 'image/jpeg', 0.86));
    if (!blob) throw new Error('Não foi possível preparar a foto neste navegador.');
    const bytes = new Uint8Array(await blob.arrayBuffer());
    let binary = '';
    for (let index = 0; index < bytes.length; index += 0x8000) binary += String.fromCharCode(...bytes.subarray(index, index + 0x8000));
    return btoa(binary);
  } finally {
    image.close();
  }
}

/** "Maria Aparecida Souza" → "MS". */
export function initials(name: string): string {
  const parts = name.trim().split(/\s+/).filter(Boolean);
  const first = parts[0]?.[0] ?? '?';
  const last = parts.length > 1 ? parts[parts.length - 1][0] : '';
  return (first + last).toUpperCase();
}
