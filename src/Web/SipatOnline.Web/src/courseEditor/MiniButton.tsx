import { cn } from '@/lib/utils';

/** An arrow or the cross of a row of the list. */
export default function MiniButton({ label, danger = false, disabled, onClick, children }: {
  label: string;
  danger?: boolean;
  disabled: boolean;
  onClick: () => void;
  children: string;
}) {
  return (
    <button
      aria-label={label}
      className={cn(
        'm-0 grid size-6 min-h-0 cursor-pointer place-items-center rounded-sm border-0 bg-transparent p-0 text-sm text-muted-foreground',
        'hover:bg-card disabled:cursor-default disabled:opacity-35',
        danger ? 'hover:text-destructive' : 'hover:text-primary',
      )}
      disabled={disabled}
      // the row under it selects on a click: this one only does its own thing
      onClick={(event) => { event.stopPropagation(); onClick(); }}
      type="button"
    >
      {children}
    </button>
  );
}
