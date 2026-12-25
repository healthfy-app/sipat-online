import { Camera, Image as ImageIcon } from 'lucide-react';
import { useEffect, useRef, useState, type ChangeEvent } from 'react';
import { cn } from '@/lib/utils';
import { CircleView } from './badge/CircleView';
import { drawFramed, firstFraming, MAX_ZOOM, readPicture } from './badge/framing';
import { failure, hint, outlineButton } from './look';
import { getErrorMessage } from '@/lib/errorMessage';
import { useCamera } from './badge/useCamera';
import { useFramingGestures, type PictureSource } from './badge/useFramingGestures';

export type { PictureSource };

const say = (error: unknown) => getErrorMessage(error, 'Não foi possível usar essa foto. Escolha outra.');

/** What to do now, or what is happening, under the circle. */
function caption(busy: boolean, live: boolean, framing: boolean, has: boolean): string {
  if (busy) return 'Preparando a foto…';
  if (live) return 'Olhe para a câmera e toque em Capturar';
  if (framing) return 'Arraste e aproxime para enquadrar o rosto';
  return has ? 'Esta é a sua foto. Se quiser, troque.' : 'De frente, em lugar claro, sem capacete nem óculos escuros';
}

/**
 * The person's picture: taken now or chosen, then dragged and brought closer until the face fits the circle. What is
 * sent is only what the circle shows, drawn again on the device.
 */
export function PictureStep({ value, source, onSource, onChange, error }: {
  /** The framed picture, as a data address; null while there is none. */
  value: string | null;
  source: PictureSource | null;
  onSource: (source: PictureSource) => void;
  onChange: (picture: string) => void;
  error: string | null;
}) {
  const circle = useRef<HTMLDivElement>(null);
  const camera = useRef<HTMLInputElement>(null);
  const gallery = useRef<HTMLInputElement>(null);
  const [shown, setShown] = useState(240);
  const [busy, setBusy] = useState(false);
  const [problem, setProblem] = useState('');

  useEffect(() => {
    const element = circle.current;
    if (!element) return;
    const measure = () => setShown(element.clientWidth || 240);
    measure();
    if (typeof ResizeObserver === 'undefined') return;
    const observer = new ResizeObserver(measure);
    observer.observe(element);
    return () => observer.disconnect();
  }, []);

  // the framing settles: the picture that will be sent is drawn from it
  const settled = useRef(onChange);
  settled.current = onChange;
  useEffect(() => {
    if (!source) return;
    const timer = window.setTimeout(() => {
      try { settled.current(drawFramed(source.picture, source.framing)); } catch (failed) { setProblem(say(failed)); }
    }, 120);
    return () => window.clearTimeout(timer);
  }, [source]);

  const { stream, video, take, shoot, stop } = useCamera(camera, blob => void takePicture(blob), setProblem);

  async function takePicture(file: Blob) {
    setBusy(true);
    setProblem('');
    try {
      const picture = await readPicture(file);
      onSource({ picture, framing: firstFraming(picture) });
    } catch (failed) { setProblem(say(failed)); } finally { setBusy(false); }
  }
  const chosen = (event: ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0];
    event.target.value = '';
    if (file) void takePicture(file);
  };
  const { press, drag, release, nudge, zoom } = useFramingGestures({ source, onSource, shown, live: stream !== null });

  return (
    <div className="grid justify-items-center gap-4 text-center">
      <div aria-label={source ? 'Enquadramento da foto. Arraste, ou use as setas, para mover.' : 'A sua foto'}
        className={cn('relative grid size-[min(16rem,62vw)] touch-none place-items-center overflow-hidden rounded-full bg-(--company-soft) text-(--company) shadow-[0_0_0_5px_var(--color-signal)] select-none',
          'focus-visible:outline-3 focus-visible:outline-offset-8 focus-visible:outline-(--company)', source && !stream && 'cursor-grab active:cursor-grabbing')}
        onKeyDown={nudge} onPointerCancel={release} onPointerDown={press} onPointerMove={drag} onPointerUp={release} ref={circle}
        role={source ? 'group' : 'img'} tabIndex={source && !stream ? 0 : undefined}>
        <CircleView live={stream !== null} shown={shown} source={source} value={value} videoRef={video} />
      </div>
      <p aria-live="polite" className={cn(hint, 'max-w-[19rem] text-balance')}>
        {caption(busy, stream !== null, source !== null, Boolean(value))}
      </p>
      {source && !stream && <input aria-label="Aproximar a foto" className="m-0 h-8 w-full max-w-[22rem] cursor-pointer accent-(--company)" max={MAX_ZOOM} min={1} step={0.01} type="range"
        onChange={event => zoom(Number(event.target.value))} value={source.framing.zoom} />}
      <input accept="image/*" aria-hidden="true" capture="user" className="hidden" onChange={chosen} ref={camera} tabIndex={-1} type="file" />
      <input accept="image/*" aria-label="Escolher uma foto" className="hidden" data-testid="signup-gallery" onChange={chosen} ref={gallery} tabIndex={-1} type="file" />
      <div className="grid w-full grid-cols-2 gap-3">
        {stream ? <>
          <button className={outlineButton} onClick={stop} type="button">Cancelar</button>
          <button className={cn(outlineButton, 'border-(--company)! bg-(--company)! text-white! hover:bg-(--company-deep)!')} onClick={shoot} type="button"><Camera aria-hidden="true" />Capturar</button>
        </> : <>
          <button className={outlineButton} disabled={busy} onClick={() => void take()} type="button"><Camera aria-hidden="true" />Tirar foto</button>
          <button className={outlineButton} disabled={busy} onClick={() => gallery.current?.click()} type="button"><ImageIcon aria-hidden="true" />Galeria</button>
        </>}
      </div>
      {(problem || error) && <p className={failure} role="alert">{problem || error}</p>}
    </div>
  );
}
