import { useState } from 'react';
import { ArrowRight } from 'lucide-react';
import { pluralize } from '@/courseEditor/courseFormat';
import type { GameReview } from './gameKit';

/** How many show before somebody asks for the rest. */
const firstOnes = 3;

/** What was missed, with how it should have gone: the last thing read of a game is the right answer. */
export function GameReviewList({ review }: { review: GameReview[] }) {
  const [open, setOpen] = useState(false);
  const shown = open ? review : review.slice(0, firstOnes);
  const more = review.length - shown.length;
  return <section aria-label="Vale rever" className="grid w-full max-w-md gap-2 text-left">
    <h4 className="m-0 font-display text-base font-bold text-white">Vale rever</h4>
    <ul className="m-0 grid list-none gap-2 p-0">
      {shown.map((item, place) => <li className="grid gap-1 rounded-2xl bg-white/8 px-4 py-3 ring-1 ring-white/10 ring-inset" key={place}>
        <p className="m-0 text-[0.9375rem] leading-snug text-white/75" data-no-translate>{item.asked}</p>
        <p className="m-0 flex items-start gap-2 text-[0.9375rem] leading-snug font-bold text-mint">
          <ArrowRight aria-hidden="true" className="mt-0.5 size-4 shrink-0" /><span data-no-translate={item.ours ? undefined : true}>{item.right}</span>
        </p>
        {item.why && <p className="m-0 text-sm leading-snug text-white/75" data-no-translate>{item.why}</p>}
      </li>)}
    </ul>
    {more > 0 && <button className="m-0 min-h-11 cursor-pointer justify-self-start rounded-full border-0 bg-transparent px-3 font-display text-[0.9375rem] font-semibold text-signal hover:bg-white/10 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-signal"
      onClick={() => setOpen(true)} type="button">{`Ver mais ${pluralize(more, 'resposta', 'respostas')}`}</button>}
  </section>;
}
