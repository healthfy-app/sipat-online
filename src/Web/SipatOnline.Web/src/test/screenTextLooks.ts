import ts from 'typescript';

/** What the place of a text in the code says of it: on the page for sure, the label of something, never on the page, or nothing. */
export type Place = 'text' | 'label' | 'code' | 'unknown';

/** The names the code gives to things ('Draft', 'Published'): what a type lists, a `case` waits for or a comparison asks. */
export function codesOf(sources: ts.SourceFile[]): Set<string> {
  const codes = new Set<string>();
  const visit = (node: ts.Node): void => {
    const { parent } = node;
    if (ts.isStringLiteral(node) && (ts.isLiteralTypeNode(parent) || ts.isCaseClause(parent)
      || (ts.isBinaryExpression(parent) && /^[!=]==$/.test(parent.operatorToken.getText())))) codes.add(node.text);
    ts.forEachChild(node, visit);
  };
  sources.forEach(visit);
  return codes;
}

// the classes that are a plain word, or a `{}` that brings more of them; every other has a hyphen, a colon or brackets in it
const plainClass = /^(\{\}|flex|grid|block|inline|hidden|contents|table|relative|absolute|fixed|sticky|static|isolate|group|peer|truncate|uppercase|lowercase|capitalize|italic|underline|border|rounded|shadow|ring|outline|transition|grow|shrink|visible|invisible|container|blur|filter|antialiased|active)!?$/;
const isClassList = (text: string) => text.split(' ').every(word => plainClass.test(word) || (/^[^\p{Lu}\s]*[-:[]\S*$/u.test(word) && /^[a-z!\-[*@.&{]/.test(word)));

/** What looks like a sentence and is not one. */
const notWords = [
  /^</, // markup: an SVG or the page of a poster
  /^[a-z][\w-]*\([^)]{2,}/, // a function of CSS: linear-gradient(…), color-mix(…), repeat(…)
  /^(\S+ (solid|dashed) |\d+ \/ span)/, // a border, a place in a grid
  /^\([a-z-]+:/, // a media query
  /\[[\w-]+[\]=^]|:not\(|^\S*:[a-z-]+\(/, // a selector
  /\b(sans-serif|monospace)\b/, // a font
  /^((-?[\d.]+|\{\})(px|rem|em|%|vh|vw|m?s)?\s?)+$/, // measures
  /^;|\w=\S*;/, // a cookie
  /^(https?:\/)?\/\S*$|^\S+\.com(\.br)?(\/\S*)?$/, // an address
  /^[a-z]+\/[\w.+-]+$/, // the type of a file
  /^(GET|POST|PUT|PATCH|DELETE)$/, // a request
];

/** The few no rule tells apart, each with the reason. */
const known: Record<string, string> = {
  'ABCDEFGHJKLMNPQRSTUVWXYZ': 'the letters a made up password takes',
  'noindex, nofollow': 'a word to the search engines',
  'CPU': 'where the camera is read, a word to MediaPipe',
};

/** One letter is an initial, a unit or a sign ("15 s", "3º"), unless it is one of the words of one letter Portuguese has. */
const hasWords = (text: string) => /\p{L}\p{L}/u.test(text) || /(^|[\s(“"])[aeoàé]($|[\s)”",.])/iu.test(text);

/**
 * Whether a text is for people. When its place does not say so it is by its looks: two words or more, or one that starts
 * with a capital, has an accent or ends in "…", and is no code of ours (a label says a word even when a code is that word).
 */
export function forPeople(text: string, place: Place, codes: Set<string>): boolean {
  if (place === 'code' || !hasWords(text) || known[text] || notWords.some(kind => kind.test(text))) return false;
  if (place === 'text') return true;
  if (/\s/.test(text)) return !isClassList(text);
  return /^\p{Lu}|[À-ÿ]|…$|\.\.\.$/u.test(text) && !/[/_:#@=<>[\]\\]|\p{Ll}\p{Lu}/u.test(text) && (place === 'label' || !codes.has(text));
}
