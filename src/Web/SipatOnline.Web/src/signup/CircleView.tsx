import { User } from 'lucide-react';
import type { Ref } from 'react';
import { layout } from './framing';
import type { PictureSource } from './useFramingGestures';

/** What is inside the circle: the camera, the picture being framed, the one already framed, or nobody yet. */
export function CircleView({ live, videoRef, source, shown, value }: {
  live: boolean; videoRef: Ref<HTMLVideoElement>; source: PictureSource | null; shown: number; value: string | null;
}) {
  const laid = source ? layout(source.picture, source.framing, shown) : null;
  if (live) return <video aria-label="Imagem da câmera" className="size-full -scale-x-100 object-cover" muted playsInline ref={videoRef} />;
  if (laid && source) {
    return <img alt="" className="pointer-events-none absolute block max-w-none" draggable={false} src={source.picture.address}
      style={{ width: laid.width, height: laid.height, left: laid.left, top: laid.top }} />;
  }
  return value ? <img alt="" className="block size-full object-cover" src={value} /> : <User aria-hidden="true" className="size-14" strokeWidth={1.6} />;
}
