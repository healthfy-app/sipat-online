import { ChevronDown } from 'lucide-react';
import { useId, useState } from 'react';
import type { HelpArticle } from '@/api';
import { cn } from '@/lib/utils';

/** The frequent questions, one open at a time. */
export function FaqList({ items }: { items: HelpArticle[] }) {
  const base = useId();
  const [open, setOpen] = useState<string | null>(null);
  return (
    <ul className="m-0 grid list-none gap-1.5 p-0">
      {items.map(item => {
        const shown = open === item.id;
        return (
          <li className={cn('overflow-hidden rounded-xl border bg-card transition-[border-color] duration-200', shown ? 'border-sipat/40' : 'border-border')} key={item.id}>
            <button aria-controls={`${base}${item.id}`} aria-expanded={shown}
              className="m-0 flex min-h-11 w-full cursor-pointer items-center gap-2.5 border-0 bg-transparent px-3.5 py-2.5 text-left text-sm leading-snug font-semibold text-foreground transition-colors hover:bg-accent/60 focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ring"
              onClick={() => setOpen(shown ? null : item.id)} type="button">
              <span className="min-w-0 flex-1 wrap-anywhere" data-no-translate>{item.question}</span>
              <ChevronDown aria-hidden="true" className={cn('size-4 shrink-0 text-muted-foreground transition-transform duration-200 ease-out', shown && 'rotate-180')} />
            </button>
            <div className={cn('grid transition-[grid-template-rows] duration-200 ease-out motion-reduce:transition-none', shown ? 'grid-rows-[1fr]' : 'grid-rows-[0fr]')} id={`${base}${item.id}`}>
              <div className="min-h-0 overflow-hidden" inert={!shown}>
                <p className="m-0 px-3.5 pb-3.5 text-sm leading-relaxed whitespace-pre-wrap wrap-anywhere text-foreground/85" data-no-translate>{item.answer}</p>
              </div>
            </div>
          </li>
        );
      })}
    </ul>
  );
}
