import { useEffect, useLayoutEffect, useRef, useState, type FocusEvent, type KeyboardEvent, type MouseEvent } from 'react';
import { getErrorMessage } from '@/lib/errorMessage';

/** The name of a title being changed: what is in the field, what is on its way to the server and what was refused. */
export function useTitleEditing({ value, editable, invalid, onCommit }: {
  value: string; editable: boolean; invalid: boolean; onCommit: (name: string) => Promise<unknown> | undefined;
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

  return { shown, open, typed, setText, slow, problem, field, title, start, close, keep, giveUp, leave, press };
}
