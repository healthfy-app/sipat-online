/**
 * Portuguese text to another language, by a dictionary keyed by the Portuguese itself. Three ways, in order: the
 * whole text; the text with its numbers taken out ("3 de 10 vídeos" finds "{} de {} vídeos"); a text with names in
 * it ("Capa de Trabalho em altura" finds "Capa de {}"). What the screens put side by side, with a middle dot
 * ("1 dia · 2 vídeos", "· 2 vídeos") or one sentence after another ("2 excluídos. Ana agora coordena Matriz."), is
 * read piece by piece, unless the cut is in a name in the middle of a sentence ("Ele está em Produção · Turno A."). A
 * label with its value or a list ("Vendo: Empresa inteira", "3 novas, 2 atualizadas") is too, when it is all of ours.
 * A text the dictionary does not know stays as it is, and so does what people write, as far as its looks can tell: what
 * one of our sentences says between quotes is always the title somebody gave.
 */
export type Dictionary = Record<string, string>;

const slot = '{}';
// between two pieces, or at the end of one whose neighbour is another element of the page
const dot = /((?:^| )·(?: |$))/;
/** What is side by side in a text, and what separates it: a middle dot or, from a sentence to the next, a line break for the space. */
const piecesOf = (text: string): string[] => (dot.test(text) ? text.split(dot) : text.replace(/([.?!]) (?=[\p{Lu}\d])/gu, '$1\n').split(/(\n)/));
// a label and its value, the items of a list, what is said between parentheses
const joints = /(: |, | \(|\))/;
const numbers = /\d+(?:[.,]\d+)*/g;
const hasLetters = /\p{L}/u;
// "07/12", and not the `{}` that stands for a name in the texts of the code
const onlyNumbers = /^[^\p{L}{]*$/u;
// "{} treinamentos": a count, whose one word would also fit the end of any sentence ("Abrir Meus treinamentos", "Bom dia")
const count = /^\{\} \p{L}+[.,:;!?]?$/u;
// After a few words of ours, what shows that the whole text is somebody's, and not a number or a name the screen put there:
// "Linha 4" and "login ana" are ours, "Linha Norte" and "Dia Mundial da Água" are not; nor is "Capa de chuva", since a name
// has a capital ("Capa de Altura"); nor "Tirar o capacete", since a name may be written "ana lima", but not "o …"
const somebodys: [RegExp, RegExp][] = [
  [/^login \{\}$/i, / /],
  [/^\p{L}+r \{\}$/u, /^([oa]s?|uma?|[dn][aeo]s?|em|com|sem|para|e) /],
  [/^\p{L}+ \{\}$/u, /^[^\d._@$-]+( |$)/],
  [/^\p{L}+ \p{L}{1,4} \{\}$/u, /^\p{Ll}+(?![\p{L}\d._@-])/u],
];
// "aberta até 17/01/2027", "3 dias · 2 vídeos", "O dia 2 está vazio.": a phrase of ours, where a name starts with a capital
const phrase = /^[\p{Ll}\d]|[.?!]$/u;
// what a screen writes between quotes when nobody gave a title: the rest of what goes there is somebody's
const untitled = /^((Dia|Módulo) \d+|o treinamento|o vídeo atual)$/;

/**
 * `ours`: how much of it is not a name. `isClosed`: that is so on both sides, and whatever is between them is the name.
 * `somebodys`: what in the place of the name shows the screen did not put it there. `quoted`: which of the names are
 * between quotes.
 */
interface Pattern { start: string; test: RegExp; translation: string; ours: number; isCount: boolean; isClosed: boolean; somebodys?: RegExp; quoted: boolean[] }
interface Sentence { text: string; ours: number }
/** The sentences a text can be: `plain` with nothing side by side in its names, `closed` and `open` with it. */
interface Sentences { plain?: Sentence; closed?: Sentence; open?: Sentence }

export function createTranslator(dictionary: Dictionary): (text: string) => string {
  const cache = new Map<string, string>();
  const known = new Map(Object.entries(dictionary));
  // of two that differ only in their capitals, the first has fewer ("Unidade e setor", "Unidade e Setor")
  const titles = new Map(Object.entries(dictionary).reverse().map(([source, translation]) => [source.toLowerCase(), translation]));
  // the texts with a name in them, tried only when nothing simpler matched; the longest (most specific) first. Each has a
  // word of its own: in "{} a {} de {}" any sentence fits.
  const patterns: Pattern[] = Object.keys(dictionary)
    .filter(source => source.includes(slot) && /\p{L}{3}/u.test(source.replaceAll(slot, ' ')))
    .sort((a, b) => b.length - a.length)
    .map(source => ({
      start: source[0],
      test: new RegExp(`^${source.split(slot).map(part => part.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')).join('(.+?)')}$`, 's'),
      translation: dictionary[source],
      ours: source.replaceAll(slot, '').length,
      isCount: count.test(source),
      isClosed: !source.startsWith(slot) && !source.endsWith(slot),
      somebodys: somebodys.find(([like]) => like.test(source))?.[1],
      quoted: [...source.matchAll(/["“]\{\}["”]|\{\}/g)].map(([place]) => place !== slot),
    }));

  // thousands of patterns, and a phone to try them on: only those that start as the text does, or with a name
  const byStart = new Map<string, Pattern[]>();
  function startingLike(text: string): Pattern[] {
    const found = byStart.get(text[0]) ?? patterns.filter(({ start }) => start === text[0] || start === slot[0]);
    byStart.set(text[0], found);
    return found;
  }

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

  /** "Fechar nova unidade", "Fechar plano da acme", "Nível médio": a title the screen wrote without its capitals. */
  function lowered(text: string): string | undefined {
    const title = titles.get(text) ?? (/^\p{Ll}/u.test(text) ? lookup(text[0].toUpperCase() + text.slice(1)) : undefined);
    return title?.replace(/^\P{L}*\p{L}(?!\p{Lu})/u, start => start.toLowerCase());
  }

  /**
   * What goes inside a sentence is itself translated when the dictionary has it; the space around it is kept. A name is
   * taken only as a whole ("Matriz"): in a part of it the words are whoever's who wrote it ("Setor Norte").
   */
  function inside(value: string): string | undefined {
    const core = value.trim();
    const translation = whole(core) ?? (phrase.test(core) ? lookup(core) ?? lowered(core) : undefined);
    return translation === undefined ? undefined : value.replace(core, () => translation);
  }

  function sentences(text: string): Sentences {
    const found: Sentences = {};
    for (const pattern of startingLike(text)) {
      const match = pattern.test.exec(text);
      if (!match || (pattern.isCount && !/\d/.test(match[1]))) continue;
      const kind = match.slice(1).every(value => piecesOf(value).length === 1) ? 'plain' : pattern.isClosed ? 'closed' : 'open';
      if (found[kind] !== undefined) continue;
      // a menu name in "Sair de {}", "3 treinamentos" in "Em uso ({})", a second sentence in "Excluir o vídeo?{}"
      const values = match.slice(1).map((value, index) => ({ value, translation: pattern.quoted[index] && !untitled.test(value) ? undefined : inside(value) }));
      if (values[0].translation === undefined && (pattern.isCount || pattern.somebodys?.test(values[0].value))) continue;
      found[kind] = { text: fill(pattern.translation, values.map(({ value, translation }) => translation ?? value)), ours: pattern.ours };
      if (kind === 'plain') break;
    }
    return found;
  }

  /** The parts of a text read one by one, with what is between them; nothing when one of them is not ours. */
  function readAll(parts: string[]): string | undefined {
    let line = '';
    for (const [index, part] of parts.entries()) {
      const read = index % 2 === 1 || onlyNumbers.test(part) ? part : lookup(part);
      if (read === undefined) return undefined;
      line += read;
    }
    return line;
  }

  /** "Ana Lima: Esse login já existe.": whose it is, and one of our sentences about it. */
  function about(text: string): string | undefined {
    const start = text.indexOf(': ') + 2;
    const said = start > 2 && /[.?!]$/.test(text) ? whole(text.slice(start)) : undefined;
    return said === undefined ? undefined : text.slice(0, start) + said;
  }

  function lookup(text: string): string | undefined {
    const asIs = whole(text);
    if (asIs !== undefined) return asIs;
    const { plain, closed, open } = sentences(text);
    if (plain !== undefined) return plain.text;
    const said = about(text);
    if (said !== undefined) return said;
    const pieces = piecesOf(text);
    if (pieces.length === 1) {
      const parts = text.split(joints);
      return parts.length === 1 ? undefined : readAll(parts);
    }
    // sentences the dictionary has only some of are what somebody wrote ("Muito bom! Parabéns!")
    if (!dot.test(text)) return readAll(pieces)?.replaceAll('\n', ' ') ?? closed?.text ?? open?.text;
    const read = pieces.map((piece, index) => (index % 2 === 0 ? lookup(piece) : undefined));
    const line = pieces.map((piece, index) => read[index] ?? piece).join('');
    if (pieces.every((piece, index) => read[index] !== undefined || !hasLetters.test(piece))) return line;
    if (closed !== undefined) return closed.text;
    // a line with a name in it, or a sentence with such a name at its end: the reading with more of our words
    const ours = pieces.filter((_, index) => read[index] !== undefined).join('').length;
    return (open?.ours ?? 0) > ours ? open?.text : ours > 0 ? line : undefined;
  }

  return function translate(text: string): string {
    const cached = cache.get(text);
    if (cached !== undefined) return cached;
    const core = text.trim().replace(/\s+/g, ' ');
    let result = text;
    if (core.length > 1 && hasLetters.test(core)) {
      const translated = lookup(core) ?? lowered(core);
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
