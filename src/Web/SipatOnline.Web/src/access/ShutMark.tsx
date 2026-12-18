import { Lock } from 'lucide-react';
import { cn } from '@/lib/utils';

/** The gray lock at the corner of an icon button that the end of the SIPAT froze. The button is `relative`. */
export function ShutDot({ className }: { className?: string }) {
  return <span aria-hidden="true" className={cn('absolute right-0.5 bottom-0.5 grid size-3.5 place-items-center rounded-full bg-muted-foreground text-white', className)}>
    <Lock className="size-2!" strokeWidth={3.2} />
  </span>;
}

/** The gray lock inside a button or a menu line. */
export function ShutIcon({ className }: { className?: string }) {
  return <Lock aria-hidden="true" className={cn('size-3.5 text-muted-foreground', className)} />;
}
