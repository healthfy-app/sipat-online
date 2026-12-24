/**
 * Portuguese text to another language, by a dictionary keyed by the Portuguese itself. Three ways, in order: the
 * whole text; the text with its numbers taken out ("3 de 10 vídeos" finds "{} de {} vídeos"); a text with names in
 * it ("Capa de Trabalho em altura" finds "Capa de {}"). What the screens put side by side with a middle dot
 * ("1 dia · 2 vídeos", "· 2 vídeos") is read piece by piece. A text the dictionary does not know stays as it is.
 */
export type Dictionary = Record<string, string>;

const slot = '{}';
// between two pieces, or at the end of one whose neighbour is another element of the page
const dot = /((?:^| )·(?: |$))/;
const numbers = /\d+(?:[.,]\d+)*/g;
// "{} treinamentos": a count, whose one word would also fit the end of any sentence ("Abrir Meus treinamentos")
const count = /^\{\} \p{L}+$/u;

interface Pattern { test: RegExp; translation: string; isCount: boolean }

export function createTranslator(dictionary: Dictionary): (text: string) => string {
  const cache = new Map<string, string>();
  // the texts with a name in them, tried only when nothing simpler matched; the longest (most specific) first
  const patterns: Pattern[] = Object.keys(dictionary)
    .filter(source => source.includes(slot) && source.replaceAll(slot, '').trim().length >= 3)
    .sort((a, b) => b.length - a.length)
    .map(source => ({
      test: new RegExp(`^${source.split(slot).map(part => part.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')).join('(.+?)')}$`, 's'),
      translation: dictionary[source],
      isCount: count.test(source),
    }));

  function fill(template: string, values: string[]): string {
    let index = 0;
    return template.replaceAll(slot, () => values[index++] ?? '');
  }

  /** What the dictionary has of the whole text, as it is or with its numbers taken out. */
  function whole(text: string): string | undefined {
    if (dictionary[text] !== undefined) return dictionary[text];
    const found: string[] = [];
    const bare = text.replace(numbers, value => { found.push(value); return slot; });
    return found.length > 0 && dictionary[bare] !== undefined ? fill(dictionary[bare], found) : undefined;
  }

  /** What goes inside a sentence is itself translated when the dictionary has it; the space around it is kept. */
  function inside(value: string): string | undefined {
    const known = whole(value.trim());
    return known === undefined ? undefined : value.replace(value.trim(), () => known);
  }

  function lookup(text: string): string | null {
    const known = whole(text);
    if (known !== undefined) return known;
    for (const pattern of patterns) {
      const match = pattern.test.exec(text);
      if (!match || match.slice(1).some(value => dot.test(value))) continue;
      // a menu name in "Sair de {}", "3 treinamentos" in "Em uso ({})", a second sentence in "Excluir o vídeo?{}"
      const values = match.slice(1).map(value => ({ value, translation: inside(value) }));
      if (pattern.isCount && values.some(({ translation }) => translation === undefined)) continue;
      return fill(pattern.translation, values.map(({ value, translation }) => translation ?? value));
    }
    const pieces = text.split(dot);
    return pieces.length > 1 ? pieces.map((piece, index) => (index % 2 === 0 && lookup(piece)) || piece).join('') : null;
  }

  return function translate(text: string): string {
    const cached = cache.get(text);
    if (cached !== undefined) return cached;
    const core = text.trim().replace(/\s+/g, ' ');
    let result = text;
    if (core.length > 1 && /\p{L}/u.test(core)) {
      const translated = lookup(core);
      if (translated !== null) {
        // the spaces around the text are layout: they stay
        result = text.slice(0, text.length - text.trimStart().length) + translated + text.slice(text.trimEnd().length);
      }
    }
    if (cache.size > 20000) cache.clear();
    cache.set(text, result);
    return result;
  };
}
