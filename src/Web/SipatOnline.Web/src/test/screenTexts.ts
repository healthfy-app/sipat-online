import { readdirSync, readFileSync } from 'node:fs';
import { join, relative, resolve, sep } from 'node:path';
import ts from 'typescript';
import { codesOf, forPeople, type Place } from './screenTextLooks';

/** A fixed text a screen can show, as the translator meets it: `{}` is where a number or a name goes. */
export interface ScreenText {
  text: string; file: string; line: number;
  /** It is in a tag marked as somebody's, which the translator leaves alone: `all` that is in it, or a `name` that may be missing. */
  mark?: 'all' | 'name';
}

/** The files whose texts never meet the translator, each with the reason. */
const elsewhere = [
  /^i18n\//, // the translator and its dictionary
  /^test\//, // what only the tests use
  /^patchNotes\/releases\.ts$/, // the notes of each version, written once, in Portuguese
  /^learning\/buddy\/(?!traits\/)([\w-]+\/)?\w+\.ts$/, // the character: its rules and its 3D; what there is to choose, which people read, is in its traits/
  /^finance\/map\/brazil\.ts$/, // the states: names and outlines, the same in every language
  /^finance\/map\/firstWords\.ts$/, // a letter to a Brazilian company: it goes out in Portuguese whatever the screen's language
  /^SipatVideoPlayer\/core\//, // the works of the player: what it shows is in react/texts.ts
];
/** A file that writes an Excel sheet: what it says is in the sheet, not on the page. */
const writesASheet = (source: string) => /\bfrom 'exceljs'|import\('exceljs'\)/.test(source);

/** Where the texts of the screens are written: the portal, and the video player it shows. */
const roots = { '': resolve(process.cwd(), 'src'), 'SipatVideoPlayer/': resolve(process.cwd(), '../SipatVideoPlayer/src') };

function filesOf(directory: string): string[] {
  return readdirSync(directory, { withFileTypes: true }).flatMap(entry => {
    const path = join(directory, entry.name);
    if (entry.isDirectory()) return filesOf(path);
    return /\.(tsx?|json)$/.test(entry.name) && !/\.(test|d)\.tsx?$/.test(entry.name) ? [path] : [];
  });
}

const slot = '{}';
const nameOf = (node: ts.Expression): string => (ts.isPropertyAccessExpression(node) ? node.name.text : ts.isIdentifier(node) ? node.text : '');
const isBinary = (node: ts.Node, ...kinds: ts.SyntaxKind[]): node is ts.BinaryExpression => ts.isBinaryExpression(node) && kinds.includes(node.operatorToken.kind);
const isFallback = (node: ts.Node): node is ts.BinaryExpression => isBinary(node, ts.SyntaxKind.QuestionQuestionToken, ts.SyntaxKind.BarBarToken);
const isPlus = (node: ts.Node): node is ts.BinaryExpression => isBinary(node, ts.SyntaxKind.PlusToken);
type Wrapper = ts.ParenthesizedExpression | ts.AsExpression | ts.NonNullExpression | ts.SatisfiesExpression;
const isWrapper = (node: ts.Node): node is Wrapper => ts.isParenthesizedExpression(node) || ts.isAsExpression(node) || ts.isNonNullExpression(node) || ts.isSatisfiesExpression(node);
const unwrap = (node: ts.Expression): ts.Expression => (isWrapper(node) ? unwrap(node.expression) : node);

/** `plural(count, 'dia', 'dias')`, whatever the file calls it: a count and its word, for one and for many. */
const isPlural = (node: ts.Node): node is ts.CallExpression => ts.isCallExpression(node) && node.arguments.length === 3
  && /^(plural|pluralize|count)$/.test(nameOf(node.expression));

/** Whether a text is put together here: a literal, a template, a sum with one of them. */
const isText = (node: ts.Node): boolean => ts.isStringLiteralLike(node) || ts.isTemplateExpression(node) || isPlural(node)
  || (isPlus(node) && [node.left, node.right].some(side => isText(unwrap(side))));

/** A text an expression can turn into, and the conditions it takes: two words that ask the same thing change together. */
interface Reading { text: string; when: Record<string, boolean> }

const together = (starts: Reading[], ends: Reading[]): Reading[] => starts.flatMap(start => ends
  .filter(end => Object.entries(end.when).every(([asked, answer]) => (start.when[asked] ?? answer) === answer))
  .map(end => ({ text: start.text + end.text, when: { ...start.when, ...end.when } })));

const either = (asked: string, yes: Reading[], no: Reading[]): Reading[] => {
  const [question, flipped] = asked.includes('!==') ? [asked.replace('!==', '==='), true] : [asked, false];
  const answered = (readings: Reading[], answer: boolean) => readings.filter(reading => (reading.when[question] ?? answer) === answer)
    .map(reading => ({ ...reading, when: { ...reading.when, [question]: answer } }));
  return [...answered(yes, !flipped), ...answered(no, flipped)];
};

/** Every text an expression can turn into; what only the running page knows is a `{}`, and goes to `rest`, to be read by itself. */
function readingsOf(expression: ts.Expression, rest: ts.Node[]): Reading[] {
  const node = unwrap(expression);
  const plain = (text: string): Reading[] => [{ text, when: {} }];
  if (ts.isStringLiteralLike(node)) return plain(node.text);
  if (ts.isTemplateExpression(node)) {
    return node.templateSpans.reduce((made, span) => together(together(made, readingsOf(span.expression, rest)), plain(span.literal.text)), plain(node.head.text));
  }
  // a sum of numbers is one number
  if (isPlus(node) && isText(node)) return together(readingsOf(node.left, rest), readingsOf(node.right, rest));
  if (ts.isConditionalExpression(node)) {
    rest.push(node.condition);
    return either(node.condition.getText(), readingsOf(node.whenTrue, rest), readingsOf(node.whenFalse, rest));
  }
  if (isFallback(node)) return [...readingsOf(node.left, rest), ...readingsOf(node.right, rest)];
  // extrasSuffix(extras): nothing, or " + 2 extras"
  if (ts.isCallExpression(node) && nameOf(node.expression) === 'extrasSuffix') return [...plain(''), ...plain(` + ${slot}`)];
  if (isPlural(node)) {
    const [count, one, many] = node.arguments;
    rest.push(count);
    return together(plain(`${slot} `), either(`${count.getText()} === 1`, readingsOf(one, rest), readingsOf(many, rest)));
  }
  rest.push(node);
  return plain(slot);
}

/** "Excluir o vídeo?{}": what is glued to the end of a sentence is another one, that is not always there. */
const withAndWithout = (text: string): string[] => (/[.?!]\{\}/.test(text) ? [text, text.replace(/([.?!])\{\}/, '$1')] : [text]);

// what the translator reads of a tag besides the text inside it, and the tags whose text it leaves alone (domTranslator.ts)
const readOfTag = new Set(['placeholder', 'title', 'aria-label', 'alt', 'aria-description', 'aria-valuetext']);
const leftAlone = /^(script|style|textarea|code|pre|noscript)$/;
/** What a component of ours writes on the page, by the name it gives to it. */
const written = /^(label|title|text|description|hint|message|empty|note|noun|word|says|subtitle|heading|eyebrow|question|answer|explanation|placeholder|aria-?label|alt|action|busyAction|confirm|detail)$/i;
/** A bibliographic reference in a data file: it is quoted as it was published, whatever the language of the page. */
const quoted = /^"reference"$/;
/** Functions that take a code, never a text for people: classes, the page's own tree, addresses, requests, formats, logs. */
const takesCode = /^(cn|cva|import|require|query\w+|closest|matches|matchMedia|getContext|createElement|\w+Attribute|\w+Header|\w+EventListener|\w+Item|\w+Property|startsWith|endsWith|includes|indexOf|split|join|replace|replaceAll|localeCompare|toLocale\w*|normalize|padStart|\w*Format|Collator|RegExp|URL|\w*Json|request|fetch|navigate|reportClientError|load)$|(^|\.)(console|headers|search|params|searchParams|query)\./;
const isCodeCall = (node: ts.Node): node is ts.CallExpression | ts.NewExpression => (ts.isCallExpression(node) || ts.isNewExpression(node))
  && (takesCode.test(nameOf(node.expression)) || takesCode.test(node.expression.getText()));

/** What the place of a text says of it. */
function placeOf(node: ts.Node): Place {
  const { parent } = node;
  if (isWrapper(parent) || isFallback(parent) || (ts.isConditionalExpression(parent) && parent.condition !== node)
    || (isBinary(parent, ts.SyntaxKind.AmpersandAmpersandToken) && parent.right === node)) return placeOf(parent);
  if (ts.isJsxExpression(parent) && !ts.isJsxAttribute(parent.parent)) return 'text';
  const attribute = ts.isJsxExpression(parent) ? parent.parent : parent;
  if (ts.isJsxAttribute(attribute)) {
    const name = attribute.name.getText();
    const isTag = /^[a-z]/.test(attribute.parent.parent.tagName.getText());
    if (isTag) return readOfTag.has(name) ? 'text' : 'code';
    return written.test(name) ? 'text' : /class(Name)?$/i.test(name) ? 'code' : 'unknown';
  }
  if (ts.isPropertyAssignment(parent)) return parent.initializer !== node || quoted.test(parent.name.getText()) ? 'code' : written.test(parent.name.getText()) ? 'label' : 'unknown';
  if (ts.isBinaryExpression(parent)) return isBinary(parent, ts.SyntaxKind.EqualsToken) ? 'unknown' : 'code';
  const isName = ts.isCaseClause(parent) || ts.isLiteralTypeNode(parent) || ts.isElementAccessExpression(parent) || ts.isImportDeclaration(parent) || ts.isExportDeclaration(parent);
  return isName ? 'code' : 'unknown';
}

/** The mark of the closest tag around a text (`data-no-translate`, domTranslator.ts). One that depends on a condition says nothing here. */
function markOver(node: ts.Node): ScreenText['mark'] {
  if (ts.isSourceFile(node)) return undefined;
  const tag = ts.isJsxElement(node) ? node.openingElement : ts.isJsxOpeningLikeElement(node) ? node : undefined;
  const mark = tag?.attributes.properties.find(item => ts.isJsxAttribute(item) && item.name.getText() === 'data-no-translate') as ts.JsxAttribute | undefined;
  const says = mark && (mark.initializer ? ts.isStringLiteral(mark.initializer) && mark.initializer.text : 'all');
  // "hints" is of the tag's own attributes, and not of what is in it
  if (says && (says !== 'hints' || tag === node)) return says === 'name' ? 'name' : 'all';
  return markOver(node.parent);
}

export function screenTexts(): ScreenText[] {
  const files = Object.entries(roots).flatMap(([name, root]) => filesOf(root).map(path => ({ path, file: name + relative(root, path).split(sep).join('/') })));
  const sources = files.flatMap(({ path, file }) => {
    const text = readFileSync(path, 'utf8');
    if (elsewhere.some(kind => kind.test(file)) || writesASheet(text)) return [];
    const kind = path.endsWith('.json') ? ts.ScriptKind.JSON : path.endsWith('x') ? ts.ScriptKind.TSX : ts.ScriptKind.TS;
    return [ts.createSourceFile(file, text, ts.ScriptTarget.Latest, true, kind)];
  });
  const codes = codesOf(sources);
  return sources.flatMap(source => {
    const found: ScreenText[] = [];
    const add = (node: ts.Node, value: string, place: Place) => {
      // 'Abrir no {provider}': a place with a name, filled by the screen
      const text = value.trim().replace(/\s+/g, ' ').replace(/\{\w+\}/g, slot);
      if (!forPeople(text, place, codes)) return;
      found.push({ text, file: source.fileName, line: source.getLineAndCharacterOfPosition(node.getStart()).line + 1, mark: markOver(node) });
    };
    const visit = (node: ts.Node): void => {
      if (ts.isJsxText(node)) return add(node, node.text, 'text');
      if (ts.isJsxElement(node) && leftAlone.test(node.openingElement.tagName.getText())) return visit(node.openingElement);
      if (isCodeCall(node)) return ts.forEachChild(node.expression, visit);
      if (isText(node)) {
        const place = placeOf(node);
        if (place === 'code') return;
        const rest: ts.Node[] = [];
        new Set(readingsOf(node as ts.Expression, rest).flatMap(reading => withAndWithout(reading.text))).forEach(text => add(node, text, place));
        rest.forEach(visit);
        return;
      }
      ts.forEachChild(node, visit);
    };
    visit(source);
    return found;
  });
}
