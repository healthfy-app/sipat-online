import { cn } from '@/lib/utils';

/** What is drawn: a hand with so many fingers up, a head leaning to a side, or a hand cutting the air. */
export type Gesture = 'one' | 'two' | 'three' | 'open' | 'straight' | 'right' | 'left' | 'swing';

/** Where each finger stands on the palm, how high it goes when it is up and how far it leans out: index, middle, ring, little. */
const fingers = [{ x: 17.5, top: 9, out: -9 }, { x: 25, top: 5, out: -3 }, { x: 32.5, top: 8, out: 3 }, { x: 40, top: 14, out: 9 }];
const raised: Partial<Record<Gesture, number>> = { one: 1, two: 2, three: 3, open: 4 };
/** How far the head leans, in degrees: the right of the picture is the person's right, as in the mirror the camera shows. */
const lean: Partial<Record<Gesture, number>> = { straight: 0, right: 22, left: -22 };
const line = { fill: 'none', stroke: 'currentColor', strokeLinecap: 'round', strokeLinejoin: 'round' } as const;

/** A hand seen from the front. The thumb is out only in the open hand, which is how the camera counts it too. */
function Hand({ up }: { up: number }) {
  const open = up === 4;
  return <g transform={open ? undefined : 'translate(-3.5 0)'}>
    {fingers.map(({ x, top, out }, place) => place < up
      ? <rect height={36 - top} key={x} rx="2.75" transform={`rotate(${out} ${x + 2.75} 36)`} width="5.5" x={x} y={top} />
      : <rect height="9" key={x} rx="2.75" width="5.5" x={x} y="25" />)}
    <rect height="22" rx="9" width="29" x="17" y="28" />
    {open ? <rect height="16" rx="2.75" transform="rotate(-50 19.5 44)" width="5.5" x="16.75" y="28" />
      : <rect height="11" rx="2.75" transform="rotate(-16 15 42)" width="5.5" x="12" y="31" />}
  </g>;
}

/** A head over its shoulders: the shoulders stay, the head leans, and an arrow says which way. */
function Head({ by }: { by: number }) {
  return <g {...line} strokeWidth="3">
    <path d="M11 54c0-7 7-10.5 17-10.5S45 47 45 54" />
    <g transform={`rotate(${by} 28 44)`}>
      <circle cx="28" cy="24" r="13.5" />
      <path d="M22.5 28.5q5.5 4.5 11 0" strokeWidth="2.5" />
      <circle cx="23" cy="21.5" fill="currentColor" r="1.9" stroke="none" />
      <circle cx="33" cy="21.5" fill="currentColor" r="1.9" stroke="none" />
    </g>
    {by !== 0 && <path d="M40 4.5q8 2.5 10.5 10m2-6.7-2 6.7-5.6-4.2" opacity=".75" strokeWidth="2.5" transform={by < 0 ? 'matrix(-1 0 0 1 56 0)' : undefined} />}
  </g>;
}

/** The gesture the camera waits for, drawn: who cannot tell from the words sees what to do. Takes the colour of its text. */
export function GestureDrawing({ shows, className }: { shows: Gesture; className?: string }) {
  const up = raised[shows];
  return <svg aria-hidden="true" className={cn('aspect-square fill-current', className)} viewBox="0 0 56 56">
    {shows === 'swing' ? <>
      {/* from one side to the other, which is what a cut is to the camera */}
      <g transform="translate(6.2 -2) scale(0.78)"><Hand up={4} /></g>
      <path {...line} d="M9 47h38M15 41l-6 6 6 6M41 41l6 6-6 6" opacity=".75" strokeWidth="3" />
    </> : up !== undefined ? <Hand up={up} /> : <Head by={lean[shows] ?? 0} />}
  </svg>;
}
