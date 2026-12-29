import type { Ref } from 'react';
import { useDroppable } from '@dnd-kit/core';
import { motion } from 'motion/react';
import { cn } from '@/lib/utils';
import { pieceOutline, type Cut } from './cut';
import { PiecePicture } from './PiecePicture';

/** A piece in its place, and how far from it it was let go, in the size of a piece. */
export interface Landed { piece: number; from: { x: number; y: number } }
/** The last place that did not take a piece; each time counts as another. */
export interface Refused { place: number; time: number }

const cell = 'pointer-events-none absolute inset-0 size-full overflow-visible';

/** The picture being put together: the outline of what is missing, and the pieces that are in. */
export function PuzzleBoard({ cut, imageUrl, faint, shown, whole, landed, refused, choosing, onPlace, ref }: {
  cut: Cut; imageUrl: string;
  /** The picture is seen faintly under the pieces. */
  faint: boolean;
  /** The picture is over everything, to be looked at. */
  shown: boolean;
  whole: boolean; landed: Landed[]; refused: Refused | null;
  /** A piece is chosen: the places wait for a tap. */
  choosing: boolean;
  onPlace: (place: number, byKeys: boolean) => void; ref: Ref<HTMLDivElement>;
}) {
  return <div className={cn('relative w-full rounded-[3px] bg-black/35 ring-1 ring-white/15 transition-shadow duration-500', whole && 'shadow-[0_0_0_4px_var(--color-signal),0_24px_60px_-18px_--alpha(var(--color-signal)/55%)]')}
    ref={ref} style={{ aspectRatio: cut.width / cut.height }}>
    {faint && <img alt="" className="absolute inset-0 size-full rounded-[3px] object-cover opacity-30" src={imageUrl} />}
    <div className="absolute inset-0 grid" style={{ gridTemplateColumns: `repeat(${cut.columns}, minmax(0, 1fr))` }}>
      {cut.right.map((_, place) => <PuzzlePlace choosing={choosing} cut={cut} imageUrl={imageUrl} key={place} landed={landed.find(({ piece }) => piece === place)}
        onPlace={onPlace} place={place} refused={refused?.place === place ? refused.time : 0} />)}
    </div>
    {(shown || whole) && <motion.img alt="" animate={{ opacity: 1 }} className="pointer-events-none absolute inset-0 z-20 size-full rounded-[3px] object-cover" initial={{ opacity: 0 }}
      src={imageUrl} transition={{ duration: whole ? 0.5 : 0.15, delay: whole ? 0.15 : 0 }} />}
  </div>;
}

function PuzzlePlace({ cut, imageUrl, place, landed, refused, choosing, onPlace }: {
  cut: Cut; imageUrl: string; place: number; landed?: Landed; refused: number; choosing: boolean; onPlace: (place: number, byKeys: boolean) => void;
}) {
  const { setNodeRef, isOver } = useDroppable({ id: `place-${place}`, disabled: !!landed });
  const outline = pieceOutline(cut, place);
  const box = `0 0 ${cut.width} ${cut.height}`;
  return <button aria-label={`Posição ${place + 1}${landed ? ', peça encaixada' : ''}`} disabled={!!landed} onClick={event => onPlace(place, event.detail === 0)} ref={setNodeRef} type="button"
    className={cn('group relative m-0 min-w-0 border-0 bg-transparent p-0 focus-visible:z-10 focus-visible:outline-3 focus-visible:-outline-offset-3 focus-visible:outline-signal',
      landed ? 'z-10' : choosing ? 'cursor-pointer' : 'cursor-default')}>
    {!landed && <svg aria-hidden="true" className={cell} viewBox={box}>
      <path className={cn('stroke-[1.5] transition-colors duration-150', isOver ? 'fill-white/30 stroke-white' : choosing ? 'fill-signal/10 stroke-signal/70 group-hover:fill-signal/30' : 'fill-white/3 stroke-white/30')}
        d={outline} vectorEffect="non-scaling-stroke" />
      {refused > 0 && <motion.path animate={{ opacity: 0 }} className="fill-coral-162/40 stroke-coral-162 stroke-2" d={outline} initial={{ opacity: 1 }} key={refused} transition={{ duration: 0.9 }} vectorEffect="non-scaling-stroke" />}
    </svg>}
    {landed && <motion.span animate={{ x: '0%', y: '0%', scale: 1 }} className="absolute inset-0" initial={{ x: `${landed.from.x * 100}%`, y: `${landed.from.y * 100}%`, scale: 1.08 }}
      transition={{ type: 'spring', stiffness: 520, damping: 32 }}>
      <svg aria-hidden="true" className={cell} viewBox={box}>
        <PiecePicture cut={cut} imageUrl={imageUrl} piece={place} />
        <motion.path animate={{ opacity: 0 }} className="fill-mint/35 stroke-mint stroke-3" d={outline} initial={{ opacity: 1 }} transition={{ duration: 0.8, delay: 0.12 }} vectorEffect="non-scaling-stroke" />
      </svg>
    </motion.span>}
  </button>;
}
