import type { ReactNode } from 'react';
import { boxText } from '@/learning/box';
import { cn } from '@/lib/utils';

/** A question about a comment, asked where the comment is, with the answers as buttons. */
export function CommentAsk({ label, note, children }: { label: string; note?: string; children: ReactNode }) {
  return (
    <div aria-label={label} className="mt-1 grid gap-2.5 rounded-xl bg-secondary p-3 motion-safe:animate-arrive" role="group">
      <p className={cn('m-0', boxText)}><strong className="font-bold">{label}</strong>{note && ` ${note}`}</p>
      <div className="flex flex-wrap gap-2">{children}</div>
    </div>
  );
}
