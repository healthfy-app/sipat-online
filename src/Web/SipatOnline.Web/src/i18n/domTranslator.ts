/**
 * Lays a language over the page: every text the screens write in Portuguese is swapped for its translation as it
 * appears, and again whenever React writes a new one. The screens themselves are not touched and know nothing of it.
 * What a person typed or named (a field's value, an editor, anything under `data-no-translate`) is left alone; the
 * hints of the field are ours, and are translated. The box in which the browser asks for a yes is not in the page, so
 * what it asks is translated on the way there.
 *
 * A screen marks somebody's text in one of three ways: `data-no-translate`, all there is in the element;
 * `data-no-translate="name"`, a name that may be missing, when a word of ours stands for it; and
 * `data-no-translate="hints"`, only the title and the labels of the element itself, not what is in it. The made-up
 * people and games of a demonstration are ours: under `data-sample` none of the three counts.
 */
const attributes = ['placeholder', 'title', 'aria-label', 'alt', 'aria-description', 'aria-valuetext'];
const skipped = new Set(['SCRIPT', 'STYLE', 'TEXTAREA', 'CODE', 'PRE', 'NOSCRIPT']);
const mark = 'data-no-translate';
const onlyHints = `[${mark}="hints"]`;
const notOurs = `[${mark}]:not(${onlyHints}),[contenteditable="true"]`;
// the words that stand where a name should be: a day or a prize nobody named, an account that is gone, who writes as a team
export const noName = new RegExp(`^(${[
  '(Dia|Módulo) \\d+', '\\d+º prêmio', 'Equipe SIPAT Online', 'Operação SIPAT Online', 'Operação', 'Administração', 'Colaborador', 'Uma pessoa do grupo',
  'Pessoa removida', 'Pessoa desativada', 'Conta excluída', 'alguém da moderação', 'Sorteio automático, na hora marcada',
  'Empresa removida', 'Vídeo removido', 'Treinamento excluído', 'Outro treinamento', 'Unidade excluída', 'Sem unidade',
].join('|')})$`);
// what changes many times a second while a video plays (the player's clock, a countdown) has no words to translate:
// the clock of the timeline ("1:02 de 5:00") is written the same in Spanish
const hasLetters = /\p{L}/u;
const clock = /^[\d:]+ de [\d:]+$/;

/** Whether a text, or a hint of the element, is ours to translate, by the marks around the place it is in. */
function isOurs(value: string, at: Element | null, isHint = false): boolean {
  const marked = isHint && at?.matches(onlyHints) ? at : at?.closest(notOurs);
  return !marked || marked.closest('[data-sample]') !== null || (marked.getAttribute(mark) === 'name' && noName.test(value.trim()));
}

export function translatePage(translate: (text: string) => string, root: HTMLElement = document.body): () => void {
  // what we wrote in each text, in each hint and in the title of the page, to tell our own change from a new text of the
  // screen's: read again, a translation can be a word of ours too ("Pago", of a payment, is also what was paid)
  const written = new WeakMap<Node, string>();
  const hints = new WeakMap<Element, Map<string, string>>();
  let heading = '';

  function text(node: Text) {
    const value = node.nodeValue ?? '';
    const parent = node.parentElement;
    if (written.get(node) === value || (parent && skipped.has(parent.tagName)) || !isOurs(value, parent)) return;
    const translated = translate(value);
    if (translated !== value) {
      written.set(node, translated);
      node.nodeValue = translated;
    }
  }

  function element(target: Element) {
    for (const name of attributes) {
      const value = target.getAttribute(name);
      if (!value || hints.get(target)?.get(name) === value || !isOurs(value, target, true)) continue;
      const translated = translate(value);
      if (translated === value) continue;
      hints.set(target, (hints.get(target) ?? new Map<string, string>()).set(name, translated));
      target.setAttribute(name, translated);
    }
  }

  function tree(node: Node) {
    if (node.nodeType === Node.TEXT_NODE) { text(node as Text); return; }
    if (node.nodeType !== Node.ELEMENT_NODE) return;
    element(node as Element);
    const walker = document.createTreeWalker(node, NodeFilter.SHOW_TEXT | NodeFilter.SHOW_ELEMENT);
    for (let next = walker.nextNode(); next; next = walker.nextNode()) {
      if (next.nodeType === Node.TEXT_NODE) text(next as Text);
      else element(next as Element);
    }
  }

  function title() {
    if (document.title === heading) return;
    heading = translate(document.title);
    if (heading !== document.title) document.title = heading;
  }

  const observer = new MutationObserver(changes => {
    for (const change of changes) {
      if (change.type === 'characterData') {
        if (hasLetters.test(change.target.nodeValue ?? '')) tree(change.target);
      } else if (change.type === 'attributes') {
        if (change.attributeName === 'aria-valuetext' && clock.test((change.target as Element).getAttribute('aria-valuetext') ?? '')) continue;
        element(change.target as Element);
      } else change.addedNodes.forEach(tree);
    }
    title();
  });
  const ask = window.confirm;
  window.confirm = message => ask.call(window, translate(message ?? ''));
  tree(root);
  title();
  observer.observe(root, { subtree: true, childList: true, characterData: true, attributes: true, attributeFilter: attributes });
  const head = new MutationObserver(title);
  const titleElement = document.querySelector('title');
  if (titleElement) head.observe(titleElement, { childList: true, characterData: true, subtree: true });
  return () => { observer.disconnect(); head.disconnect(); window.confirm = ask; };
}
