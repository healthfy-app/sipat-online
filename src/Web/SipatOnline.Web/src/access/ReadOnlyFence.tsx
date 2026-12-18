import { Lock } from 'lucide-react';
import type { ReactNode } from 'react';
import { usePlan } from '@/plans/PlanContext';

/**
 * A page of the company's panel once its SIPAT is over: it still reads, but what it changes is locked (the form's own
 * buttons and fields go gray), with one line on top that says why and explains when clicked. The operation is never held.
 */
export default function ReadOnlyFence({ children }: { children: ReactNode }) {
  const { readOnly, explain } = usePlan();
  if (!readOnly) return <>{children}</>;
  return <>
    <button className="mb-3 inline-flex min-h-9 w-fit max-w-full cursor-pointer items-center gap-2 rounded-lg border border-border bg-muted/60 px-3 text-left text-sm text-muted-foreground hover:bg-muted"
      onClick={() => explain('closed')} type="button">
      <Lock aria-hidden="true" className="size-4 shrink-0" /> A SIPAT terminou: esta página só pode ser lida. Por quê?
    </button>
    <fieldset className="contents" disabled>{children}</fieldset>
  </>;
}
