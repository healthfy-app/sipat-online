import { useState } from 'react';
import { ShieldCheck, Sparkles } from 'lucide-react';
import { cn } from '@/lib/utils';
import { subjectIcon } from '../subjectIcon';

/** A side of the card: both lie in the same place, back to back. */
const side = 'absolute inset-0 rounded-xl [-webkit-backface-visibility:hidden] [backface-visibility:hidden]';
/** The back: a soft light and stripes over green, inside a golden line. */
const back = 'grid place-items-center text-signal shadow-[inset_0_0_0_2px_--alpha(var(--color-signal)/45%),0_10px_18px_-10px_rgb(0_0_0/80%)] '
  + '[background:radial-gradient(circle_at_30%_15%,rgb(255_255_255/22%),transparent_50%),repeating-linear-gradient(45deg,rgb(255_255_255/5%)_0_8px,transparent_8px_16px),linear-gradient(150deg,var(--color-fern-435),var(--color-forest-glow))]';

/**
 * A card of the memory game: turned down, turned up, or one of a pair already found, with the number of the pair.
 * In a pair with a picture, one card is the picture and the other only the words.
 */
export function MemoryCard({ text, picture, plain, first, place, wordy, open, found, shaking, disabled, onTurn }: {
  /** What the card says; of a picture, what it shows. */
  text: string;
  /** The picture this card shows in place of its words. */
  picture: string | null;
  /** The card that goes with a picture: its words alone, with no drawing of its own. */
  plain: boolean;
  /** The first of its pair: the two halves have icons of two colours. */
  first: boolean;
  place: number;
  /** Too much to read for an icon to fit. */
  wordy: boolean;
  open: boolean; found: number | null; shaking: boolean; disabled: boolean; onTurn: () => void;
}) {
  const Icon = subjectIcon(text, first ? ShieldCheck : Sparkles);
  // a picture that did not come leaves its words, and the game goes on
  const [seen, setSeen] = useState<'waiting' | 'here' | 'lost'>('waiting');
  const pictured = !!picture && seen !== 'lost';
  return <button aria-label={open ? `${pictured ? `Foto: ${text}` : text}${found ? ', par encontrado' : ''}` : `Revelar carta ${place}`} aria-pressed={open}
    className={cn('group relative min-w-0 cursor-pointer rounded-xl border-0 bg-transparent p-0 disabled:cursor-default',
      'focus-visible:outline-3 focus-visible:outline-offset-3 focus-visible:outline-signal focus-visible:outline-solid', shaking && 'motion-safe:animate-card-shake')}
    data-no-translate={open && !found ? 'hints' : undefined} disabled={disabled} onClick={onTurn} type="button">
    <span className={cn('absolute inset-0 transition-[transform] duration-480 ease-[cubic-bezier(.2,.8,.25,1.15)] [transform-style:preserve-3d] motion-reduce:transition-none',
      open ? '[transform:rotateY(180deg)]' : 'group-enabled:group-hover:[transform:translateY(-3px)_rotateY(8deg)]')}>
      <span aria-hidden="true" className={cn(side, back)}><ShieldCheck className="size-8" strokeWidth={1.5} /></span>
      <span className={cn(side, 'flex flex-col items-center justify-center gap-1.5 overflow-hidden bg-white px-1.5 py-2 text-center text-forest [transform:rotateY(180deg)]',
        found && 'bg-action-soft shadow-[inset_0_0_0_3px_var(--color-mint)] motion-safe:animate-card-pop', shaking && 'bg-coral-51 shadow-[inset_0_0_0_3px_var(--color-coral-162)]')}>
        {!wordy && !plain && !pictured && <span aria-hidden="true" className={cn('grid size-9 shrink-0 place-items-center rounded-full', first ? 'bg-moss-48 text-action' : 'bg-signal-soft text-signal-ink')}>
          <Icon className="size-5" />
        </span>}
        <span className={cn('max-w-full leading-tight font-bold [overflow-wrap:anywhere] hyphens-auto', plain ? 'text-[0.9375rem] @lg:text-base' : 'text-sm @lg:text-[0.9375rem]')} data-no-translate>{text}</span>
        {/* over its words: the middle square of the picture, as large as the card lets it be */}
        {pictured && <span className={cn('absolute inset-1.5 grid place-items-center transition-opacity duration-200 [container-type:size]', seen === 'here' ? 'bg-white opacity-100' : 'opacity-0')}>
          <img alt="" className="size-[100cqmin] rounded-lg object-cover" draggable={false} onError={() => setSeen('lost')} onLoad={() => setSeen('here')} src={picture} />
        </span>}
        {found !== null && <span aria-hidden="true" className="absolute -top-1.5 -right-1.5 grid size-6 place-items-center rounded-full bg-signal font-display text-sm font-bold text-forest-deep shadow-panel">{found}</span>}
      </span>
    </span>
  </button>;
}
