import type { Building2 } from 'lucide-react';
import { cn } from '@/lib/utils';

/** One of the two lists of the dialog; a dot says it was touched. */
export function PlacementTab({ label, Icon, selected, changed, onSelect }: {
  label: string; Icon: typeof Building2; selected: boolean; changed: boolean; onSelect: () => void;
}) {
  return <button aria-selected={selected} className={cn('inline-flex h-9 flex-1 items-center justify-center gap-1.5 rounded-md border-0 px-3 text-sm font-semibold',
    selected ? 'bg-card text-foreground shadow-card' : 'bg-transparent text-muted-foreground hover:text-foreground')}
    onClick={onSelect} role="tab" type="button"><Icon className="size-4" /> {label}{changed && <span aria-label="alterado" className="size-1.5 rounded-full bg-primary" />}</button>;
}
