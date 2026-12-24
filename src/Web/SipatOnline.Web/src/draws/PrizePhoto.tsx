import { Gift } from 'lucide-react';
import { useEffect, useState } from 'react';
import { request } from '@/api/http';
import { cn } from '@/lib/utils';
import { colors } from '@/ui/colors';

const LIMIT = 110_000;

async function encode(bitmap: ImageBitmap, side: number, quality: number): Promise<Blob | null> {
  const scale = Math.min(1, side / Math.max(bitmap.width, bitmap.height));
  const canvas = document.createElement('canvas');
  canvas.width = Math.max(1, Math.round(bitmap.width * scale));
  canvas.height = Math.max(1, Math.round(bitmap.height * scale));
  const context = canvas.getContext('2d');
  if (!context) return null;
  context.fillStyle = colors.white;
  context.fillRect(0, 0, canvas.width, canvas.height);
  context.imageSmoothingQuality = 'high';
  context.drawImage(bitmap, 0, 0, canvas.width, canvas.height);
  const as = (type: string) => new Promise<Blob | null>(resolve => canvas.toBlob(resolve, type, quality));
  // a browser that cannot write WebP answers with another type: JPEG then
  const webp = await as('image/webp');
  return webp?.type === 'image/webp' ? webp : as('image/jpeg');
}

/**
 * A prize photo made small before it is sent (800 px on its longest side, WebP or JPEG), in base64 as the draw takes it.
 * Ten of them fit in one request. A picture the browser cannot read is refused here, with the reason.
 */
export async function shrinkPhoto(file: File): Promise<string> {
  const bitmap = await createImageBitmap(file).catch(() => { throw new Error('Não foi possível abrir esta imagem. Escolha uma foto PNG, JPEG ou WebP.'); });
  try {
    for (const [side, quality] of [[800, 0.84], [800, 0.7], [600, 0.7], [480, 0.6]] as const) {
      const blob = await encode(bitmap, side, quality);
      if (blob && blob.size <= LIMIT) {
        const bytes = new Uint8Array(await blob.arrayBuffer());
        let text = '';
        for (let at = 0; at < bytes.length; at += 0x8000) text += String.fromCharCode(...bytes.subarray(at, at + 0x8000));
        return btoa(text);
      }
    }
    throw new Error('Esta imagem ficou grande demais. Escolha outra foto.');
  } finally { bitmap.close(); }
}

/** The photo of a prize, read through the API (the operation's company goes with it), or nothing while it loads or when there is none. */
function usePhoto(url: string | null | undefined): string | null {
  const [shown, setShown] = useState<string | null>(null);
  useEffect(() => {
    if (!url) { setShown(null); return undefined; }
    let current = true;
    let made: string | null = null;
    request(url).then(answer => answer.blob()).then(blob => {
      if (!current) return;
      made = URL.createObjectURL(blob);
      setShown(made);
    }, () => current && setShown(null));
    return () => { current = false; if (made) URL.revokeObjectURL(made); };
  }, [url]);
  return shown;
}

/**
 * A prize's picture: the photo sent with the draw (or one chosen just now, by `src`), or a gift on the brand's green when
 * there is none. Square by default; the size and the corners come from `className`.
 */
export default function PrizePhoto({ url, src, alt, className, iconClassName }: { url?: string | null; src?: string | null; alt: string; className?: string; iconClassName?: string }) {
  const loaded = usePhoto(src ? null : url);
  const shown = src ?? loaded;
  return <span className={cn('relative grid aspect-square shrink-0 place-items-center overflow-hidden rounded-xl bg-[radial-gradient(120%_120%_at_30%_0%,var(--color-sipat)_0%,var(--color-forest-deep)_75%)]', className)}>
    {shown
      ? <img alt={alt} className="absolute inset-0 size-full object-cover" data-no-translate="name" src={shown} />
      : <Gift aria-hidden="true" className={cn('size-1/2 max-h-12 max-w-12 text-signal', iconClassName)} />}
  </span>;
}
