import { useContext, useEffect, useId, useRef, useState, type FormEvent } from 'react';
import { cn } from '@/lib/utils';
import { quiet, solid } from './commentStyles';
import { MAXIMUM } from './commentText';
import { Writing } from './writingContext';
import { sayError } from '@/lib/errorMessage';

/** Where a comment or an answer is written. Ctrl+Enter sends it; what is refused stays written, with the reason under it. */
export function CommentComposer({ label, placeholder, action, busyAction, text, onText, onSend, onCancel, autoFocus = false }: {
  label: string;
  placeholder: string;
  action: string;
  busyAction: string;
  text: string;
  onText: (text: string) => void;
  onSend: (body: string) => Promise<void>;
  onCancel?: () => void;
  autoFocus?: boolean;
}) {
  const id = useId();
  const field = useRef<HTMLTextAreaElement>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [focused, setFocused] = useState(false);
  const tell = useContext(Writing);
  const writing = focused || text.trim().length > 0;
  useEffect(() => { tell(id, writing); return () => tell(id, false); }, [tell, id, writing]);
  // the field that comes with a tap on "Responder" takes the cursor
  useEffect(() => { if (autoFocus) field.current?.focus(); }, [autoFocus]);

  const send = async () => {
    const body = text.trim();
    if (!body || busy) return;
    setBusy(true);
    setError('');
    try { await onSend(body); } catch (failure) { setError(sayError(failure)); } finally { setBusy(false); }
  };
  return (
    <form className="grid min-w-0 gap-2" onSubmit={(event: FormEvent) => { event.preventDefault(); void send(); }}>
      <label className="sr-only" htmlFor={id}>{label}</label>
      <textarea
        aria-describedby={error ? `${id}-error` : undefined} aria-invalid={error ? true : undefined}
        className="m-0 field-sizing-content max-h-72 min-h-14 w-full resize-none rounded-2xl border border-(--learner-border,#dfe6e3) bg-card px-4 py-3 text-base! leading-normal font-medium! text-foreground transition-[border-color,box-shadow] duration-150 placeholder:text-muted-foreground focus:border-(--learner-action,#0f7a3d) focus:shadow-[0_0_0_4px_rgb(15_122_61/12%)] focus:outline-none aria-invalid:border-destructive"
        id={id} maxLength={MAXIMUM} onBlur={() => setFocused(false)} onChange={event => { onText(event.target.value); setError(''); }} onFocus={() => setFocused(true)}
        onKeyDown={event => { if (event.key === 'Enter' && (event.ctrlKey || event.metaKey)) { event.preventDefault(); void send(); } }}
        placeholder={placeholder} ref={field} rows={2} value={text}
      />
      {error && <p className="m-0 text-sm font-semibold text-destructive" id={`${id}-error`} role="alert">{error}</p>}
      <div className="flex flex-wrap items-center justify-end gap-2">
        <span aria-hidden="true" className={cn('mr-auto text-[0.8125rem] font-semibold tabular-nums text-muted-foreground', text.length >= MAXIMUM && 'text-destructive')}>{text.length}/{MAXIMUM}</span>
        {onCancel && <button className={quiet} disabled={busy} onClick={onCancel} type="button">Cancelar</button>}
        <button className={solid} disabled={busy || text.trim().length === 0} type="submit">{busy ? busyAction : action}</button>
      </div>
    </form>
  );
}
