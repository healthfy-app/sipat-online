import type { ClipboardEvent } from 'react';
import { Plus, Trash2 } from 'lucide-react';
import type { GameContent } from '@/api';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { boardWord, fitsOnBoard } from '@/games/words/boardWord';
import { limits } from '@/lib/limits';
import { cn } from '@/lib/utils';
import PairPhoto from './PairPhoto';
import { useRowFocus } from './useRowFocus';

type Pair = NonNullable<GameContent['pairs']>[number];

const aboutWords = `De ${limits.fewestPieces} a ${limits.mostPieces} palavras, com ${limits.fewestLetters} a ${limits.mostLetters} letras cada uma. No jogo elas aparecem sem acento, sem espaço e sem hífen.`;
const word = { first: 'Palavra', second: 'O que quer dizer', add: 'Adicionar palavra', isWord: true };
/** What the two sides of a pair are in each kind of game made of pairs. */
const kinds = {
  Memory: {
    first: 'Carta', second: 'Combina com', add: 'Adicionar par', isWord: false,
    about: `De ${limits.fewestPieces} a ${limits.mostPieces} pares. Com foto, uma carta mostra a foto e a outra o texto que combina com ela: o equipamento e o que ele protege, a placa e o que ela diz. Sem foto, as duas cartas são de texto.`,
  },
  WordSearch: { ...word, about: `${aboutWords} Cada partida esconde até ${limits.hiddenWords} delas.` },
  SecretWord: { ...word, about: `${aboutWords} Cada partida sorteia até ${limits.guessedWords} delas.` },
};

/** A list copied from a sheet or a text: a pair a line, its sides apart by a tab, a bar, a semicolon, a colon or a dash. */
const pastedPairs = (text: string): Pair[] => text.split(/\r?\n/).filter(line => line.trim()).map(line => {
  const { index = line.length, 0: mark = '' } = /\t|\||;|:\s|\s[-–—]\s/.exec(line) ?? {};
  return { first: line.slice(0, index).trim(), second: line.slice(index + mark.length).trim() };
});

/** The pairs of a game, a row each: the cards that go together, or the words with what they mean. */
export default function PairsEditor({ kind, pairs, onChange }: { kind: keyof typeof kinds; pairs: Pair[]; onChange: (pairs: Pair[]) => void }) {
  const { first, second, add, about, isWord } = kinds[kind];
  const pictured = kind === 'Memory';
  const { rowAt, focusRow } = useRowFocus();
  const update = (index: number, change: Partial<Pair>) => onChange(pairs.map((pair, current) => (current === index ? { ...pair, ...change } : pair)));
  const written = pairs.map(pair => boardWord(pair.first));

  function paste(event: ClipboardEvent, index: number) {
    const found = pastedPairs(event.clipboardData.getData('text'));
    if (found.length < 2) return;
    event.preventDefault();
    // the row the list lands on keeps its picture
  found[0] = { ...found[0], imageUrl: pairs[index].imageUrl };
    onChange([...pairs.slice(0, index), ...found, ...pairs.slice(index + 1).filter(pair => pair.first || pair.second || pair.imageUrl)].slice(0, limits.mostPieces));
  }

  function wrongWith(index: number) {
    if (!isWord || !pairs[index].first.trim()) return null;
    if (!fitsOnBoard(written[index])) return `Use de ${limits.fewestLetters} a ${limits.mostLetters} letras.`;
    return written.indexOf(written[index]) < index ? 'Esta palavra já está na lista.' : null;
  }

  return <div className="grid gap-3">
    <p className="m-0 text-xs leading-relaxed text-muted-foreground">{about} Você pode colar uma lista de uma planilha.</p>
    <ol className="m-0 grid list-none gap-2.5 p-0">
      {pairs.map((pair, index) => {
        const wrong = wrongWith(index);
        const required = index < limits.fewestPieces || !!pair.first || !!pair.second || !!pair.imageUrl;
        return <li className={cn('grid items-start gap-2 max-sm:rounded-lg max-sm:border max-sm:border-border max-sm:p-2',
          pictured ? 'grid-cols-[auto_minmax(0,2fr)_minmax(0,3fr)_auto] max-sm:grid-cols-[auto_minmax(0,1fr)_auto]' : 'grid-cols-[minmax(0,2fr)_minmax(0,3fr)_auto] max-sm:grid-cols-[minmax(0,1fr)_auto]')} key={index}>
          {pictured && <PairPhoto imageUrl={pair.imageUrl} onImage={imageUrl => update(index, { imageUrl })} row={index + 1} />}
          <div className="grid gap-1">
            <Input aria-invalid={wrong ? true : undefined} aria-label={`${first} ${index + 1}`} maxLength={limits.gameText} onChange={event => update(index, { first: event.target.value })} onPaste={event => paste(event, index)}
              placeholder={pair.imageUrl ? 'O que a foto mostra' : index === 0 ? 'Ex.: Capacete' : first} ref={rowAt(index)} required={required} value={pair.first} />
            {wrong && <span className="text-xs font-medium text-destructive" role="alert">{wrong}</span>}
          </div>
          <Input aria-label={`${second} ${index + 1}`} className={pictured ? 'max-sm:col-span-3' : 'max-sm:col-span-2'} maxLength={limits.gameText} onChange={event => update(index, { second: event.target.value })}
            placeholder={index === 0 ? 'Ex.: Protege a cabeça' : second} required={required} value={pair.second} />
          <Button aria-label={`Remover a linha ${index + 1}`} className={cn('max-sm:row-start-1', pictured ? 'max-sm:col-start-3' : 'max-sm:col-start-2')} disabled={pairs.length <= limits.fewestPieces}
            onClick={() => onChange(pairs.filter((_, current) => current !== index))} size="icon-sm" variant="ghost"><Trash2 /></Button>
        </li>;
      })}
    </ol>
    {pairs.length < limits.mostPieces && <Button className="justify-self-start" onClick={() => { onChange([...pairs, { first: '', second: '' }]); focusRow(pairs.length); }} variant="outline">
      <Plus /> {add}
    </Button>}
  </div>;
}
