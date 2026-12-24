import { Camera, Image as ImageIcon, User } from 'lucide-react';
import { useEffect, useRef, useState, type ChangeEvent, type KeyboardEvent, type PointerEvent } from 'react';
import { cn } from '@/lib/utils';
import { dragged, drawFramed, firstFraming, keepInside, layout, MAX_ZOOM, readPicture, type ChosenPicture, type Framing } from './framing';
import { failure, hint, outlineButton } from './look';
import { getErrorMessage } from '@/lib/errorMessage';

/** The picture being framed, kept by the page so that coming back to this step finds it as it was left. */
export interface PictureSource { picture: ChosenPicture; framing: Framing }

const say = (error: unknown) => getErrorMessage(error, 'Não foi possível usar essa foto. Escolha outra.');
/** A phone takes the picture with its own camera app; a computer shows the camera right in the circle. */
const hasLiveCamera = () => typeof navigator !== 'undefined' && !!navigator.mediaDevices?.getUserMedia
  && typeof window.matchMedia === 'function' && window.matchMedia('(hover: hover) and (pointer: fine)').matches;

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
  const video = useRef<HTMLVideoElement>(null);
  const pointers = useRef(new Map<number, { x: number; y: number }>());
  const [shown, setShown] = useState(240);
  const [busy, setBusy] = useState(false);
  const [problem, setProblem] = useState('');
  const [stream, setStream] = useState<MediaStream | null>(null);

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

  // the camera is let go when it is no longer on screen
  useEffect(() => {
    if (!stream) return;
    if (video.current) { video.current.srcObject = stream; void video.current.play().catch(() => undefined); }
    return () => stream.getTracks().forEach(track => track.stop());
  }, [stream]);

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

  async function take() {
    setProblem('');
    if (!hasLiveCamera()) { camera.current?.click(); return; }
    try {
      setStream(await navigator.mediaDevices.getUserMedia({ video: { facingMode: 'user', width: { ideal: 1280 }, height: { ideal: 960 } }, audio: false }));
    } catch { setProblem('Não conseguimos abrir a câmera. Libere o acesso a ela no navegador ou escolha uma foto da galeria.'); }
  }
  function shoot() {
    const element = video.current;
    if (!element || element.videoWidth === 0) return;
    const canvas = document.createElement('canvas');
    canvas.width = element.videoWidth;
    canvas.height = element.videoHeight;
    const context = canvas.getContext('2d');
    if (!context) return;
    // as in a mirror, the way the person saw themselves
    context.translate(canvas.width, 0);
    context.scale(-1, 1);
    context.drawImage(element, 0, 0);
    setStream(null);
    canvas.toBlob(blob => { if (blob) void takePicture(blob); }, 'image/jpeg', 0.92);
  }

  const move = (change: (current: PictureSource) => Framing) => { if (source) onSource({ ...source, framing: change(source) }); };
  const press = (event: PointerEvent<HTMLDivElement>) => {
    if (!source || stream) return;
    event.currentTarget.setPointerCapture?.(event.pointerId);
    pointers.current.set(event.pointerId, { x: event.clientX, y: event.clientY });
  };
  const drag = (event: PointerEvent<HTMLDivElement>) => {
    const before = pointers.current.get(event.pointerId);
    if (!source || !before) return;
    const now = { x: event.clientX, y: event.clientY };
    const other = [...pointers.current].find(([id]) => id !== event.pointerId)?.[1];
    pointers.current.set(event.pointerId, now);
    if (!other) { move(current => dragged(current.picture, current.framing, now.x - before.x, now.y - before.y, shown)); return; }
    // two fingers: apart brings closer, together takes away
    const distance = (point: { x: number; y: number }) => Math.max(1, Math.hypot(point.x - other.x, point.y - other.y));
    move(current => keepInside(current.picture, { ...current.framing, zoom: current.framing.zoom * (distance(now) / distance(before)) }));
  };
  const release = (event: PointerEvent<HTMLDivElement>) => { pointers.current.delete(event.pointerId); };
  const nudge = (event: KeyboardEvent<HTMLDivElement>) => {
    const step = { ArrowLeft: [12, 0], ArrowRight: [-12, 0], ArrowUp: [0, 12], ArrowDown: [0, -12] }[event.key];
    if (!source || !step) return;
    event.preventDefault();
    move(current => dragged(current.picture, current.framing, step[0], step[1], shown));
  };

  const laid = source ? layout(source.picture, source.framing, shown) : null;
  return (
    <div className="grid justify-items-center gap-4 text-center">
      <div aria-label={source ? 'Enquadramento da foto. Arraste, ou use as setas, para mover.' : 'A sua foto'}
        className={cn('relative grid size-[min(16rem,62vw)] touch-none place-items-center overflow-hidden rounded-full bg-(--company-soft) text-(--company) shadow-[0_0_0_5px_var(--color-signal)] select-none',
          'focus-visible:outline-3 focus-visible:outline-offset-8 focus-visible:outline-(--company)', source && !stream && 'cursor-grab active:cursor-grabbing')}
        onKeyDown={nudge} onPointerCancel={release} onPointerDown={press} onPointerMove={drag} onPointerUp={release} ref={circle}
        role={source ? 'group' : 'img'} tabIndex={source && !stream ? 0 : undefined}>
        {stream ? <video aria-label="Imagem da câmera" className="size-full -scale-x-100 object-cover" muted playsInline ref={video} />
          : laid && source ? <img alt="" className="pointer-events-none absolute block max-w-none" draggable={false} src={source.picture.address}
            style={{ width: laid.width, height: laid.height, left: laid.left, top: laid.top }} />
            : value ? <img alt="" className="block size-full object-cover" src={value} />
              : <User aria-hidden="true" className="size-14" strokeWidth={1.6} />}
      </div>
      <p aria-live="polite" className={cn(hint, 'max-w-[19rem] text-balance')}>
        {busy ? 'Preparando a foto…' : stream ? 'Olhe para a câmera e toque em Capturar'
          : source ? 'Arraste e aproxime para enquadrar o rosto'
            : value ? 'Esta é a sua foto. Se quiser, troque.' : 'De frente, em lugar claro, sem capacete nem óculos escuros'}
      </p>
      {source && !stream && <input aria-label="Aproximar a foto" className="m-0 h-8 w-full max-w-[22rem] cursor-pointer accent-(--company)" max={MAX_ZOOM} min={1} step={0.01} type="range"
        onChange={event => move(current => keepInside(current.picture, { ...current.framing, zoom: Number(event.target.value) }))} value={source.framing.zoom} />}
      <input accept="image/*" aria-hidden="true" capture="user" className="hidden" onChange={chosen} ref={camera} tabIndex={-1} type="file" />
      <input accept="image/*" aria-label="Escolher uma foto" className="hidden" data-testid="signup-gallery" onChange={chosen} ref={gallery} tabIndex={-1} type="file" />
      <div className="grid w-full grid-cols-2 gap-3">
        {stream ? <>
          <button className={outlineButton} onClick={() => setStream(null)} type="button">Cancelar</button>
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
