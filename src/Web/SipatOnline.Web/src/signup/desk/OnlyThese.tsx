import { X } from 'lucide-react';
import type { ReactNode } from 'react';

/** What a column is showing only of, and the way back to all it has. */
export function OnlyThese({ onAll, children }: { onAll: () => void; children: ReactNode }) {
  return (
    <span className="inline-flex min-h-8 max-w-full items-center gap-1 justify-self-start rounded-full bg-accent pr-1 pl-3 text-[0.8125rem] font-medium text-accent-foreground">
      <span className="min-w-0 truncate">{children}</span>
      <button
        aria-label="Mostrar todos"
        className="relative m-0 grid size-6 min-h-0 shrink-0 cursor-pointer place-items-center rounded-full border-0 bg-transparent p-0 text-inherit after:absolute after:-inset-2 hover:bg-card focus-visible:outline-2 focus-visible:outline-ring"
        onClick={onAll}
        title="Mostrar todos"
        type="button"
      >
        <X aria-hidden="true" className="size-3.5" />
      </button>
    </span>
  );
}
