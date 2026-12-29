import { useEffect, useRef } from 'react';
import { cn } from '@/lib/utils';
import type { CameraSession } from './readings';
import { placeVideo } from './session';
import { useMissing } from './useCamera';

const lost = { face: 'Volte a olhar para a tela.', hand: 'Mostre a mão para a câmera.' } as const;
const noticeAt = { top: 'top-5', middle: 'top-1/2 -translate-y-1/2' } as const;

/** The camera as a mirror, behind what the game puts over it. The video belongs to the session: here it is only given a place. */
export function Mirror({ camera, shade, notice }: {
  camera: CameraSession; /** What darkens the picture, for the words over it to be read. */ shade: string;
  /** Where nothing covers the word that nobody is being seen; null where the game already says what to do. */ notice: keyof typeof noticeAt | null;
}) {
  const box = useRef<HTMLDivElement>(null);
  const missing = useMissing(camera);
  useEffect(() => {
    const { video } = camera;
    video.className = 'absolute inset-0 size-full -scale-x-100 object-cover';
    placeVideo(video, box.current);
    return () => placeVideo(video, null);
  }, [camera]);
  return <div className="absolute inset-0 overflow-hidden bg-forest-deep" ref={box}>
    <span aria-hidden="true" className={cn('absolute inset-0', shade)} />
    {missing && notice && <p className={cn('absolute left-1/2 m-0 w-max max-w-[90%] -translate-x-1/2 rounded-full bg-forest-deep/90 px-4 py-2 text-center text-[0.9375rem] font-semibold text-white', noticeAt[notice])} role="status">{lost[camera.kind]}</p>}
  </div>;
}
