/**
 * Portuguese text to another language, by a dictionary keyed by the Portuguese itself. Three ways, in order: the
 * whole text; the text with its numbers taken out ("3 de 10 vídeos" finds "{} de {} vídeos"); a text with names in
 * it ("Capa de Trabalho em altura" finds "Capa de {}"). What the screens put side by side, with a middle dot
 * ("1 dia · 2 vídeos", "· 2 vídeos") or one sentence after another ("2 excluídos. Ana agora coordena Matriz."), is
 * read piece by piece, unless the cut is in a name in the middle of a sentence ("Ele está em Produção · Turno A.").
 * A text the dictionary does not know stays as it is.
 */
export type Dictionary = Record<string, string>;

const slot = '{}';
/**
 * What is side by side in a text, and between one piece and the next what separates them: a middle dot (at the end of a
 * piece, when its neighbour is another element of the page) or, from a sentence to the next, a line break for the space.
 */
const piecesOf = (text: string): string[] => text.replace(/([.?!]) (?=[\p{Lu}\d])/gu, '$1\n').split(/((?:^| )·(?: |$)|\n)/);
const numbers = /\d+(?:[.,]\d+)*/g;
// "{} treinamentos": a count, whose one word would also fit the end of any sentence ("Abrir Meus treinamentos")
const count = /^\{\} \p{L}+[.,:;!?]?$/u;
const hasLetters = /\p{L}/u;

/** `ours`: how much of it is not a name. `isClosed`: that is so on both sides, and whatever is between them is the name. */
interface Pattern { test: RegExp; translation: string; ours: number; isCount: boolean; isClosed: boolean }
interface Sentence { text: string; ours: number }
/** The sentences a text can be: `plain` with nothing side by side in its names, `closed` and `open` with it. */
interface Sentences { plain?: Sentence; closed?: Sentence; open?: Sentence }

export function createTranslator(dictionary: Dictionary): (text: string) => string {
  const cache = new Map<string, string>();
  const known = new Map(Object.entries(dictionary));
  // the texts with a name in them, tried only when nothing simpler matched; the longest (most specific) first
  const patterns: Pattern[] = Object.keys(dictionary)
    .filter(source => source.includes(slot) && source.replaceAll(slot, '').trim().length >= 3)
    .sort((a, b) => b.length - a.length)
    .map(source => ({
      test: new RegExp(`^${source.split(slot).map(part => part.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')).join('(.+?)')}$`, 's'),
      translation: dictionary[source],
      ours: source.replaceAll(slot, '').length,
      isCount: count.test(source),
      isClosed: !source.startsWith(slot) && !source.endsWith(slot),
    }));

  function fill(template: string, values: string[]): string {
    let index = 0;
    return template.replaceAll(slot, () => values[index++] ?? '');
  }

  /** What the dictionary has of the whole text, as it is or with its numbers taken out. */
  function whole(text: string): string | undefined {
    const values: string[] = [];
    const bare = known.get(text) ?? known.get(text.replace(numbers, value => { values.push(value); return slot; }));
    return bare === undefined ? undefined : fill(bare, values);
  }

  /** What goes inside a sentence is itself translated when the dictionary has it; the space around it is kept. */
  function inside(value: string): string | undefined {
    const translation = whole(value.trim());
    return translation === undefined ? undefined : value.replace(value.trim(), () => translation);
  }

  function sentences(text: string): Sentences {
    const found: Sentences = {};
    for (const pattern of patterns) {
      const match = pattern.test.exec(text);
      if (!match) continue;
      const kind = match.slice(1).every(value => piecesOf(value).length === 1) ? 'plain' : pattern.isClosed ? 'closed' : 'open';
      if (found[kind] !== undefined) continue;
      // a menu name in "Sair de {}", "3 treinamentos" in "Em uso ({})", a second sentence in "Excluir o vídeo?{}"
      const values = match.slice(1).map(value => ({ value, translation: inside(value) }));
      if (pattern.isCount && values.some(({ translation }) => translation === undefined)) continue;
      found[kind] = { text: fill(pattern.translation, values.map(({ value, translation }) => translation ?? value)), ours: pattern.ours };
      if (kind === 'plain') break;
    }
    return found;
  }

  function lookup(text: string): string | undefined {
    const asIs = whole(text);
    if (asIs !== undefined) return asIs;
    const { plain, closed, open } = sentences(text);
    if (plain !== undefined) return plain.text;
    const pieces = piecesOf(text);
    if (pieces.length === 1) return undefined;
    const read = pieces.map((piece, index) => (index % 2 === 0 ? lookup(piece) : undefined));
    const line = pieces.map((piece, index) => read[index] ?? piece).join('').replaceAll('\n', ' ');
    const isLine = pieces.every((piece, index) => read[index] !== undefined || !hasLetters.test(piece));
    if (isLine) return line;
    if (closed !== undefined) return closed.text;
    // half known, or a sentence with such a name at its end: the reading with more of our words in it
    const ours = pieces.filter((_, index) => read[index] !== undefined).join('').length;
    return (open?.ours ?? 0) > ours ? open?.text : ours > 0 ? line : undefined;
  }

  return function translate(text: string): string {
    const cached = cache.get(text);
    if (cached !== undefined) return cached;
    const core = text.trim().replace(/\s+/g, ' ');
    let result = text;
    if (core.length > 1 && hasLetters.test(core)) {
      const translated = lookup(core);
      if (translated !== undefined) {
        // the spaces around the text are layout: they stay
        result = text.slice(0, text.length - text.trimStart().length) + translated + text.slice(text.trimEnd().length);
      }
    }
    if (cache.size > 20000) cache.clear();
    cache.set(text, result);
    return result;
  };
}
