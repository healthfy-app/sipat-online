import type { ComponentProps } from 'react';
import { cn } from '@/lib/utils';
import { Button } from './button';

const note = 'rounded-md px-3 py-2 text-sm font-medium';

/**
 * What went wrong, said where the person is looking; nothing while nothing did. With `retry` the way to try again stands
 * beside it. `framed` is for a white page, where the soft red alone would not be seen.
 */
export function ErrorNote({ framed = false, retry, className, children, ...props }: ComponentProps<'div'> & { framed?: boolean; retry?: () => unknown }) {
  if (!children) return null;
  return (
    <div className={cn(
      note, 'bg-destructive-soft text-destructive',
      framed && 'rounded-[0.5625rem] border border-destructive-line px-3.5 py-3 text-[0.84rem] font-normal leading-[1.5]',
      retry && 'flex flex-wrap items-center gap-3',
      className,
    )} role="alert" {...props}>
      {retry ? <><p className="m-0">{children}</p><Button onClick={() => void retry()} size="sm" variant="outline">Tentar novamente</Button></> : children}
    </div>
  );
}

/** What was just done; nothing before that. `standing` keeps its place for screen readers, which then read it aloud as it arrives. */
export function DoneNote({ standing = false, className, children, ...props }: ComponentProps<'p'> & { standing?: boolean }) {
  if (!children && !standing) return null;
  return <p className={cn('m-0 bg-success-soft text-success', note, className, !children && 'sr-only')} role="status" {...props}>{children}</p>;
}

/** What the person should know before going on. */
export function WarningNote({ className, ...props }: ComponentProps<'p'>) {
  return <p className={cn('m-0 bg-warning-soft text-warning', note, className)} role="status" {...props} />;
}
