import { Ban, Check, Minus, Plus } from 'lucide-react';
import { useState } from 'react';
import { BuddyPicture } from '@/learning/buddy/BuddyPicture';
import { draws3d, savesData } from '@/learning/buddy/device';
import { closeUps, type PicturedField } from '@/learning/buddy/shots';
import type { Look } from '@/learning/buddy/traits/fields';
import { cn } from '@/lib/utils';

const focused = 'focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--rank-tint)';

export interface Pickable {
  label: string; picked: boolean; onPick: () => void;
  /** Tab stops at it: at one of each group, the chosen one; the arrows go to the others (arrows.ts) */
  reached: boolean;
}

/** One thing to choose, seen on the person, with its name under it; only the name where the device does not draw. */
export function Picture({ look, field, label, picked, reached, onPick }: { look: Look; field: PicturedField } & Pickable) {
  // a tone of skin is known by sight: its name is only a number
  const named = field !== 'skin';
  const [drawn, setDrawn] = useState(() => draws3d() && !savesData());
  return <button aria-checked={picked} aria-label={label} onClick={onPick} role={field === 'marks' ? 'checkbox' : 'radio'} tabIndex={reached ? 0 : -1} type="button"
    className={cn('group m-0 grid min-w-0 cursor-pointer content-start gap-1.5 rounded-2xl border-0 bg-transparent p-0 text-center text-[0.9375rem] leading-[1.15] transition-transform duration-150 active:scale-[0.97]', focused,
      picked ? 'font-bold text-white' : 'font-medium text-white/85')}>
    {drawn && <span className={cn('relative block overflow-hidden rounded-2xl transition-[background-color,box-shadow] duration-150', field === 'outfit' ? 'aspect-[4/5]' : named ? 'aspect-square' : 'aspect-[5/4]',
      picked ? 'bg-white/24 ring-4 ring-white' : 'bg-white/10 ring-1 ring-white/12 group-hover:bg-white/20')}>
      <BuddyPicture look={look} onFail={() => setDrawn(false)} shot={closeUps[field]} />
      {picked && <span className="absolute right-1.5 bottom-1.5 grid size-7 place-items-center rounded-full bg-white text-(--rank-ink)"><Check aria-hidden="true" className="size-4.5" strokeWidth={3.5} /></span>}
    </span>}
    {(named || !drawn) && <span className={cn('px-0.5', !drawn && 'grid min-h-16 place-items-center rounded-2xl px-2', !drawn && (picked ? 'bg-white text-(--rank-ink)' : 'bg-white/12'))}>{label}</span>}
  </button>;
}

/** A colour to choose. */
export function Swatch({ color, label, picked, reached, onPick }: { color?: string } & Pickable) {
  return <button aria-checked={picked} aria-label={label} onClick={onPick} role="radio" style={{ backgroundColor: color }} tabIndex={reached ? 0 : -1} title={label} type="button"
    className={cn('m-0 grid size-12 cursor-pointer place-items-center rounded-full border-0 p-0 ring-offset-2 max-[24rem]:size-11 ring-offset-(--rank-mid) transition-[box-shadow,transform] duration-150 active:scale-[0.95]', focused,
      picked ? 'ring-3 ring-white' : 'ring-2 ring-white/15 hover:ring-white/45', !color && 'bg-white/12 text-white/80')}>
    {picked
      ? <Check aria-hidden="true" className="size-6 text-white drop-shadow-[0_1px_2px_rgb(0_0_0/75%)]" strokeWidth={3.5} />
      : !color && <Ban aria-hidden="true" className="size-6" />}
  </button>;
}

/** After the most usual ones: the way to the rest, in the place of one more. */
export function MoreTile({ open, round = false, onClick }: { open: boolean; round?: boolean; onClick: () => void }) {
  const Icon = open ? Minus : Plus;
  return <button aria-expanded={open} aria-label={open ? 'Ver menos' : 'Ver mais'} onClick={onClick} type="button"
    className={cn('group m-0 cursor-pointer border-0 bg-transparent p-0 text-white/85', focused, round ? 'grid size-12 place-items-center rounded-full' : 'grid min-w-0 content-start gap-1.5 rounded-2xl text-center text-[0.9375rem] leading-[1.15] font-medium')}>
    <span className={cn('grid w-full place-items-center border-2 border-dashed border-white/35 transition-colors duration-150 group-hover:bg-white/12', round ? 'size-12 rounded-full' : 'aspect-square rounded-2xl')}>
      <Icon aria-hidden="true" className={round ? 'size-6' : 'size-9'} strokeWidth={2.25} />
    </span>
    {!round && <span>{open ? 'Ver menos' : 'Ver mais'}</span>}
  </button>;
}
