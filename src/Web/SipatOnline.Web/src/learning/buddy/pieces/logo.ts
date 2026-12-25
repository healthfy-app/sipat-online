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
