import { Lock } from 'lucide-react';
import { useEffect, useRef, type ReactNode } from 'react';
import { usePlan } from '@/plans/PlanContext';

/** The fields of a form that is marked as a change: they cannot be typed in or picked once the SIPAT is over. */
const fields = 'input:not([type="search"]):not([type="button"]):not([type="submit"]), textarea, select';

/**
 * A page of the company's panel once its SIPAT is over: it still reads (search, filters, "Carregar mais", preview and
 * copying a link keep working), but whatever carries `data-write` goes gray and, clicked, says why. A form marked
 * `data-write` cannot be submitted and its fields are read-only. Menu lines live out of the page (in a portal) where this
 * cannot see them: `DropdownMenuItem` marked `data-write` explains by itself. One line on top says it too. The operation is never held.
 */
export default function ReadOnlyFence({ children }: { children: ReactNode }) {
  const { readOnly, explain } = usePlan();
  const root = useRef<HTMLDivElement>(null);

  // file pickers and the fields of marked forms are shut as the page draws them (it fills in as its data arrives)
  useEffect(() => {
    const node = root.current;
    if (!readOnly || !node) return;
    const shut = () => {
      for (const element of node.querySelectorAll('input[type="file"][data-write]')) element.setAttribute('disabled', '');
      for (const element of node.querySelectorAll(`form[data-write] :is(${fields})`)) {
        element.setAttribute(element.matches('select, [type="checkbox"], [type="radio"], [type="color"]') ? 'disabled' : 'readonly', '');
      }
    };
    shut();
    const watch = new MutationObserver(shut);
    watch.observe(node, { childList: true, subtree: true });
    return () => watch.disconnect();
  }, [readOnly]);

  if (!readOnly) return <>{children}</>;
  const stop = (event: { target: EventTarget; preventDefault: () => void; stopPropagation: () => void }) => {
    if (!(event.target instanceof Element)) return;
    const marked = event.target.closest('[data-write]');
    // a marked form is a change as a whole, but only its controls answer: its own text does not
    if (!marked || (marked.matches('form') && !event.target.closest('input, textarea, select, button, label, a'))) return;
    event.preventDefault(); event.stopPropagation(); explain('closed');
  };
  return <>
    <button className="mb-3 inline-flex min-h-9 w-fit max-w-full cursor-pointer items-center gap-2 rounded-lg border border-border bg-muted/60 px-3 text-left text-sm text-muted-foreground hover:bg-muted"
      onClick={() => explain('closed')} type="button">
      <Lock aria-hidden="true" className="size-4 shrink-0" /> A SIPAT terminou: esta página só pode ser lida. Por quê?
    </button>
    <div className="contents [&_[data-write]]:opacity-60 [&_[data-write]]:cursor-not-allowed [&_form[data-write]]:opacity-100" onClickCapture={stop}
      onDropCapture={event => { if ((event.target as Element).closest?.("[data-write]")) { event.preventDefault(); event.stopPropagation(); explain("closed"); } }}
      onSubmitCapture={event => { if ((event.target as Element).closest('[data-write]')) { event.preventDefault(); explain('closed'); } }} ref={root}>{children}</div>
  </>;
}
