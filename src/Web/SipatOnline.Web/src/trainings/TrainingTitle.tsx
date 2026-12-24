import { Check, Pencil, X } from 'lucide-react';
import { useEffect, useLayoutEffect, useRef, useState, type FocusEvent, type KeyboardEvent, type MouseEvent, type Ref } from 'react';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import { getErrorMessage } from '@/lib/errorMessage';
import { limits } from '@/lib/limits';

/** The title and its field are one box with the same letters: one opens in the place of the other and nothing moves. */
const sameBox = 'm-0 -mx-2 block min-h-0 max-w-[calc(100%+1rem)] rounded-md border border-dashed px-2 py-1 text-left text-inherit [font:inherit]! [letter-spacing:inherit]';

/**
 * The name of a training, changed in its own title: a click on it (or on the pencil) opens the field with everything
 * selected. Enter, the check or leaving the field keep the new name; Esc or the cross give it up, and so does a blank one.
 * A name the server refuses goes back to the field with the reason, to be tried again.
 * Its pieces go side by side in the row it is put in (a wrapping flex).
 */
export default function TrainingTitle({ value, fallback, editable, invalid = false, compact = false, onCommit, className, openClassName, headingRef }: {
  /** The name as it is saved. */
  value: string;
  /** What the title says while there is no name. */
  fallback: string;
  editable: boolean;
  /** The name is missing and was asked for: the field stays open until it has one. */
  invalid?: boolean;
  /** Beside small letters: smaller buttons. */
  compact?: boolean;
  /** Keeps the new name. What it promises is waited for, with the new name already in the title. */
  onCommit: (name: string) => Promise<unknown> | undefined;
  className?: string;
  /** The room the title takes while it is being edited. */
  openClassName?: string;
  headingRef?: Ref<HTMLHeadingElement>;
}) {
  // what is in the field; null while it is closed
  const [text, setText] = useState<string | null>(null);
  // the name on its way to the server, and whether it is taking long enough to say so
  const [pending, setPending] = useState<string | null>(null);
  const [slow, setSlow] = useState(false);
  const [problem, setProblem] = useState('');
  const field = useRef<HTMLTextAreaElement>(null);
  const title = useRef<HTMLButtonElement>(null);
  // the last name asked for: the answer about an older one changes nothing
  const asked = useRef<object | null>(null);
  // the field as it was opened: by the keyboard (which gets the title back when it closes), or by a name refused
  const opening = useRef({ byKeyboard: false, refused: false });
  const toTitle = useRef(false);
  const pressed = useRef(false);

  const shown = pending ?? value;
  const open = editable && (text !== null || invalid);
  const typed = text ?? shown;
  const unsaved = pending !== null || (open && typed.trim() !== '' && typed.trim() !== shown);

  useLayoutEffect(() => {
    const input = field.current;
    if (!open || !input) {
      if (toTitle.current) title.current?.focus();
      toTitle.current = false;
      return;
    }
    if (!opening.current.refused) { input.focus(); input.select(); return; }
    // the person may be elsewhere by now: the field comes back, and leaves them there
    if (document.activeElement !== document.body) return;
    input.focus();
    input.setSelectionRange(input.value.length, input.value.length);
  }, [open]);

  // a browser without field-sizing does not make the field as tall as its text
  useLayoutEffect(() => {
    const input = field.current;
    if (!input || typeof CSS === 'undefined' || CSS.supports('field-sizing', 'content')) return;
    input.style.height = 'auto';
    input.style.height = `${input.scrollHeight + input.offsetHeight - input.clientHeight}px`;
  }, [open, typed]);

  useEffect(() => {
    if (!open) return;
    const follow = (event: Event) => { pressed.current = event.type === 'pointerdown'; };
    const types = ['pointerdown', 'pointerup', 'pointercancel'];
    for (const type of types) window.addEventListener(type, follow, true);
    return () => { for (const type of types) window.removeEventListener(type, follow, true); pressed.current = false; };
  }, [open]);

  useEffect(() => {
    if (pending === null) { setSlow(false); return; }
    const timer = window.setTimeout(() => setSlow(true), 500);
    return () => window.clearTimeout(timer);
  }, [pending]);

  useEffect(() => {
    if (!unsaved) return;
    const warn = (event: BeforeUnloadEvent) => { event.preventDefault(); };
    window.addEventListener('beforeunload', warn);
    return () => window.removeEventListener('beforeunload', warn);
  }, [unsaved]);

  function start(event: MouseEvent) {
    opening.current = { byKeyboard: event.detail === 0, refused: false };
    setProblem('');
    setText(shown);
  }

  function close(byKey = false) {
    toTitle.current = byKey && opening.current.byKeyboard;
    setText(null);
  }

  function keep(name = typed.trim()) {
    setProblem('');
    if (!name || name === shown) return;
    const done = onCommit(name);
    if (!done) return;
    const mine = {};
    asked.current = mine;
    setPending(name);
    done.then(() => {
      if (asked.current === mine) setPending(null);
    }, failure => {
      if (asked.current !== mine) return;
      setPending(null);
      setProblem(getErrorMessage(failure));
      opening.current = { byKeyboard: false, refused: true };
      // another name may be being typed by now: that one stays
      setText(current => current ?? name);
    });
  }

  function giveUp() { setProblem(''); close(true); }

  function leave(event: FocusEvent) {
    // the window lost the focus, not the field: it waits for the person to come back
    if (document.activeElement === event.currentTarget) return;
    const here = opening.current;
    keep();
    // closing can change the height of the page: in the middle of a click, what is being clicked would move from under the pointer
    const shut = () => window.setTimeout(() => { if (opening.current === here) close(); });
    if (!pressed.current) { shut(); return; }
    const over = new AbortController();
    for (const type of ['pointerup', 'pointercancel']) window.addEventListener(type, () => { over.abort(); shut(); }, { signal: over.signal });
  }

  function press(event: KeyboardEvent) {
    // an accent being composed takes the Enter that ends it
    if (event.nativeEvent.isComposing) return;
    if (event.key === 'Enter') { event.preventDefault(); keep(); close(true); }
    if (event.key === 'Escape') { event.preventDefault(); event.stopPropagation(); giveUp(); }
  }

  const heading = shown ? <span data-no-translate>{shown}</span> : fallback;
  const button = compact ? 'size-7 min-h-7 [&_svg]:size-3.5!' : 'max-[760px]:-my-1.5 max-[760px]:size-11 max-[760px]:min-h-11';
  return <>
    <h1 className={cn('min-w-0 max-w-full', className, open && (openClassName ?? 'min-w-80 max-[760px]:min-w-0 max-[760px]:basis-full'))} ref={headingRef} tabIndex={headingRef ? -1 : undefined}>
      {open
        ? <textarea aria-invalid={invalid || problem !== ''} aria-label="Nome do treinamento"
          className={cn(sameBox, 'w-auto min-w-[calc(100%+1rem)] resize-none overflow-hidden border-border bg-card field-sizing-content focus-visible:border-ring focus-visible:ring-[3px] focus-visible:ring-ring/15 focus-visible:outline-none aria-invalid:border-destructive aria-invalid:ring-destructive/15')}
          cols={Math.min(60, Math.max(20, typed.length))} data-name-issue={invalid ? true : undefined} enterKeyHint="done" maxLength={limits.trainingTitle} onBlur={leave}
          onChange={event => setText(event.target.value.replace(/\s*[\r\n]+\s*/g, ' '))} onKeyDown={press}
          placeholder="Ex.: SIPAT 2026" ref={field} rows={1} value={typed} />
        : editable
          ? <button className={cn(sameBox, 'cursor-text border-transparent bg-transparent whitespace-normal hover:border-input hover:bg-muted focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring')}
            onClick={start} ref={title} title="Clique para trocar o nome" type="button">{heading}</button>
          : heading}
    </h1>
    {editable && !open && <Button aria-label="Renomear o treinamento" className={button} onClick={start} size="icon-sm" title="Trocar o nome" variant="ghost"><Pencil /></Button>}
    {open && <span className="flex shrink-0 items-center gap-1">
      {/* a press on them leaves the field where it is: they decide what happens to what is in it */}
      <Button aria-label="Salvar o nome" className={cn(button, 'text-primary')} onClick={() => { keep(); close(); }} onMouseDown={event => event.preventDefault()} size="icon-sm" tabIndex={-1} title="Salvar (Enter)" variant="ghost"><Check /></Button>
      {!invalid && <Button aria-label="Desistir do nome novo" className={button} onClick={giveUp} onMouseDown={event => event.preventDefault()} size="icon-sm" tabIndex={-1} title="Desistir (Esc)" variant="ghost"><X /></Button>}
    </span>}
    {slow && <span className="text-xs text-muted-foreground" role="status">Salvando o nome...</span>}
    {problem && <p className="order-last m-0 basis-full text-sm font-medium text-destructive" role="alert">{problem}</p>}
  </>;
}
