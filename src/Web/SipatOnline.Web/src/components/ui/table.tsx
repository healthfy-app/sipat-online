import { createContext, useContext, type ComponentProps } from 'react';
import { cn } from '@/lib/utils';
import { cascade } from '@/ui/motion';

/** The table of an operations page: a bordered box without shadow, a tinted header and taller lines. It goes after the caller's classes. */
const Panel = createContext(false);

export function Table({ className, panel = false, ...props }: ComponentProps<'table'> & { panel?: boolean }) {
  return (
    <Panel value={panel}>
      <div className={cn('relative w-full overflow-x-auto bg-card', panel ? 'rounded-[1.25rem] border border-edge' : 'rounded-lg shadow-card')} data-slot="table-container">
        <table className={cn('m-0 w-full caption-bottom border-collapse text-sm', className)} data-slot="table" {...props} />
      </div>
    </Panel>
  );
}

export function TableHeader({ className, ...props }: ComponentProps<'thead'>) {
  return <thead className={cn('[&_tr]:border-b [&_tr]:border-border [&_tr]:hover:bg-transparent', className)} data-slot="table-header" {...props} />;
}

export function TableBody({ className, ...props }: ComponentProps<'tbody'>) {
  return <tbody className={cn('[&_tr:last-child]:border-0', cascade, className)} data-slot="table-body" {...props} />;
}

export function TableRow({ className, ...props }: ComponentProps<'tr'>) {
  const panel = useContext(Panel);
  return <tr className={cn('border-b border-border transition-colors hover:bg-muted/60 data-[state=selected]:bg-accent', className, panel && 'transition-[background-color] duration-160 ease-[ease] [tbody_&]:hover:bg-paper')} data-slot="table-row" {...props} />;
}

export function TableHead({ className, ...props }: ComponentProps<'th'>) {
  const panel = useContext(Panel);
  return (
    <th
      className={cn(
        'h-10 whitespace-nowrap bg-transparent px-4 text-left align-middle text-[0.6875rem] font-semibold uppercase tracking-[0.06em] text-muted-foreground',
        className,
        panel && 'h-11 bg-mist-44 text-ink-soft',
      )}
      data-slot="table-head"
      {...props}
    />
  );
}

export function TableCell({ className, ...props }: ComponentProps<'td'>) {
  const panel = useContext(Panel);
  return <td className={cn('px-4 py-3 align-middle', className, panel && 'py-[0.9rem]')} data-slot="table-cell" {...props} />;
}
