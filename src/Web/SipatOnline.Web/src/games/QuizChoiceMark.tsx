import { Check, X } from 'lucide-react';
import { Sparkle } from '@/components/ui/sparkle';
import { cn } from '@/lib/utils';

/** The letter of an alternative, which turns into right or wrong once answered. */
export function QuizChoiceMark({ state, place, isPicked }: { state: 'idle' | 'right' | 'wrong' | 'dim'; place: number; isPicked: boolean }) {
  return (
    <span aria-hidden="true" className={cn('relative grid size-9 shrink-0 place-items-center rounded-full font-display text-sm font-bold transition-colors duration-150',
      state === 'right' ? 'bg-action text-white' : state === 'wrong' ? 'bg-destructive text-white'
        : state === 'idle' ? 'bg-forest text-white group-hover:bg-signal group-hover:text-forest-deep' : 'bg-forest text-white')}>
      {state === 'right' ? <Check className="size-4" /> : state === 'wrong' ? <X className="size-4" /> : String.fromCharCode(65 + place)}
      {state === 'right' && isPicked && <>
        <Sparkle className="absolute -top-2 -right-2 size-3 text-gold-193 opacity-0 motion-safe:animate-twinkle" />
        <Sparkle className="absolute -bottom-1.5 -left-2 size-2 text-action opacity-0 motion-safe:animate-twinkle [animation-delay:700ms]" />
      </>}
    </span>
  );
}
