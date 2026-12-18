import { Lock } from 'lucide-react';
import { useEffect, useRef, type ReactNode } from 'react';
import { usePlan } from '@/plans/PlanContext';

/** What a control says it does, when that is changing something (a search, a filter, a preview or a copied link are not). */
const writes = /\b(salvar|salvando|criar|novo|nova|adicionar|incluir|excluir|remover|apagar|enviar|publicar|aprovar|recusar|importar|trocar|gerar|alterar|renomear|cadastrar|ativar|desativar|inativar|reativar|confirmar|aplicar|limpar lista|upload|carregar|substituir|definir|restaurar)\b/i;
const controls = 'button, [role="button"], [role="menuitem"], input[type="submit"], input[type="file"], input[type="checkbox"], input[type="color"], textarea, input:not([type]), input[type="text"], input[type="email"], input[type="url"], input[type="number"], input[type="tel"]';

/** A control of the page that changes something: a file picker, a form field, or a button named for a change. */
const changes = (element: Element): boolean => {
  if (element.matches('input[type="file"], input[type="color"], textarea, input[type="submit"]')) return true;
  if (element.closest('[role="search"]')) return false;
  if (element.matches('input')) return !!element.closest('form') && element.getAttribute('type') !== 'search';
  return writes.test((element.getAttribute('aria-label') ?? element.textContent ?? '').trim());
};

/**
 * A page of the company's panel once its SIPAT is over: it still reads (search, filters, preview and copying a link keep
 * working), but what changes something goes gray and, clicked, says why. One line on top says it too. The operation is never held.
 */
export default function ReadOnlyFence({ children }: { children: ReactNode }) {
  const { readOnly, explain } = usePlan();
  const root = useRef<HTMLDivElement>(null);

  // the write controls turn gray as the page draws them (it fills in as its data arrives)
  useEffect(() => {
    const node = root.current;
    if (!readOnly || !node) return;
    const mark = () => {
      for (const element of node.querySelectorAll(controls)) {
        if (changes(element)) {
          element.setAttribute('data-shut', '');
          element.setAttribute('aria-disabled', 'true');
          if (element.matches('input[type="file"]')) element.setAttribute('disabled', '');
          else if (element.matches('textarea, input')) element.setAttribute('readonly', '');
        }
      }
    };
    mark();
    const watch = new MutationObserver(mark);
    watch.observe(node, { childList: true, subtree: true });
    return () => watch.disconnect();
  }, [readOnly]);

  if (!readOnly) return <>{children}</>;
  const stop = (event: { target: EventTarget; preventDefault: () => void; stopPropagation: () => void }) => {
    if (!(event.target instanceof Element)) return;
    const control = event.target.closest(controls);
    if (control?.hasAttribute('data-shut')) { event.preventDefault(); event.stopPropagation(); explain('closed'); }
  };
  return <>
    <button className="mb-3 inline-flex min-h-9 w-fit max-w-full cursor-pointer items-center gap-2 rounded-lg border border-border bg-muted/60 px-3 text-left text-sm text-muted-foreground hover:bg-muted"
      onClick={() => explain('closed')} type="button">
      <Lock aria-hidden="true" className="size-4 shrink-0" /> A SIPAT terminou: esta página só pode ser lida. Por quê?
    </button>
    <div className="contents [&_[data-shut]]:cursor-not-allowed [&_[data-shut]]:opacity-50" onClickCapture={stop}
      onSubmitCapture={event => { event.preventDefault(); explain('closed'); }} ref={root}>{children}</div>
  </>;
}
