import type { ReactNode } from 'react';
import { errorText } from '../components/ui';

/**
 * A field of the purchase: its label, what goes in it, and under it the error, or else the hint. What a field shows about
 * itself as it is typed (the brand of a card) goes in `aside`, at the end of the label's line, where it takes no room
 * from the text; a field that may show it says so even while there is nothing to show, so that nothing moves when it comes.
 */
export function Field({ id, label, aside, error, hint, children }: { id: string; label: string; aside?: ReactNode; error?: string; hint?: string; children: ReactNode }) {
  const name = <label htmlFor={id} className="text-sm font-bold">{label}</label>;
  return (
    <div className="flex flex-col gap-2">
      {aside === undefined ? name : <div className="flex items-baseline justify-between gap-3">{name}{aside}</div>}
      {children}
      {error
        ? <p id={`${id}-erro`} className={errorText}>{error}</p>
        : hint && <p id={`${id}-dica`} className="text-[13px] text-muted">{hint}</p>}
    </div>
  );
}
