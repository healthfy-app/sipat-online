import type { ComponentProps } from 'react';
import { cn } from '@/lib/utils';

/**
 * What went wrong, said where the person is looking; nothing while nothing did. `framed` is for a white page, where the
 * soft red alone would not be seen.
 */
export function ErrorNote({ framed = false, className, children, ...props }: ComponentProps<'div'> & { framed?: boolean }) {
  if (!children) return null;
  return (
    <div className={cn(
      'rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive',
      framed && 'rounded-[0.5625rem] border border-destructive-line px-3.5 py-3 text-[0.84rem] font-normal leading-[1.5]',
      className,
    )} role="alert" {...props}>{children}</div>
  );
}
