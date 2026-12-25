import { Check, Trophy } from 'lucide-react';
import { Link } from 'react-router-dom';
import { cn } from '@/lib/utils';
import { ActionButton } from '@/ranking/Stage';

/** Where the character is kept: the button, and beside it that it worked, with the way to see it, or why it did not. */
export function SaveBar({ busy, changed, note, onSave, className }: {
  busy: boolean; changed: boolean; note: { text: string; failed: boolean } | null; onSave: () => void; className?: string;
}) {
  return <div className={cn('flex items-center justify-end gap-x-4 gap-y-2.5 px-5 py-3 max-sm:flex-col max-sm:items-stretch', className)}>
    {note && <p className={cn('m-0 min-w-0 flex-1 text-[0.9375rem] leading-snug font-bold', note.failed ? 'text-coral-163' : 'text-(--rank-tint)')} role={note.failed ? 'alert' : 'status'}>
      {note.text}{!note.failed && <> <Link className="inline-flex items-center gap-1.5 rounded text-white underline-offset-4 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--rank-tint)"
        to="/learning/ranking"><Trophy aria-hidden="true" className="size-4 text-signal" />Ver no ranking</Link></>}
    </p>}
    <ActionButton disabled={busy || !changed} onClick={onSave}>
      <Check aria-hidden="true" className="size-4" />{busy ? 'Salvando…' : 'Salvar avatar'}
    </ActionButton>
  </div>;
}
