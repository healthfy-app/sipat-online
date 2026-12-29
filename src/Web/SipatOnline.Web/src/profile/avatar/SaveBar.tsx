import { ArrowRight, Check, Trophy } from 'lucide-react';
import { Link } from 'react-router-dom';
import { cn } from '@/lib/utils';
import { bigButton } from './bigButton';

/** What to do now, always in the same place: go on to what can be changed next, or keep the character. Once kept, the way to see it. */
export function SaveBar({ busy, changed, note, onNext, onSave, className }: {
  busy: boolean; changed: boolean; note: { text: string; failed: boolean } | null;
  /** on to the next subject; not from the last one */
  onNext?: () => void;
  onSave: () => void; className?: string;
}) {
  const kept = note && !note.failed && !changed;
  return <div className={cn('grid gap-3 px-4 py-3 sm:px-5', className)}>
    {note && <p className={cn('m-0 text-center text-base leading-snug font-bold', note.failed ? 'text-coral-163' : 'text-white')} role={note.failed ? 'alert' : 'status'}>{note.text}</p>}
    <div className="grid auto-cols-fr grid-flow-col gap-3">
      {kept ? <Link className={bigButton()} to="/learning/ranking"><Trophy aria-hidden="true" className="size-5" />Ver no ranking</Link> : <>
        {onNext && <button className={bigButton(true)} onClick={onNext} type="button">Próximo<ArrowRight aria-hidden="true" className="size-5" /></button>}
        <button className={bigButton()} disabled={busy || !changed} onClick={onSave} type="button"><Check aria-hidden="true" className="size-5" strokeWidth={3} />{busy ? 'Salvando…' : 'Salvar'}</button>
      </>}
    </div>
  </div>;
}
