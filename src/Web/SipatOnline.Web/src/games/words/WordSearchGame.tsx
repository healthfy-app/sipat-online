import { useEffect, useState } from 'react';
import { Check, Lightbulb, RefreshCw } from 'lucide-react';
import { limits } from '@/lib/limits';
import { cn } from '@/lib/utils';
import { levelOf } from '../difficulty';
import { resultOf, type BoardProps } from '../gameKit';
import { GameMessage } from '../GameMessage';
import { stageButton } from '../stageLooks';
import { useLastMoment } from '../useLastMoment';
import { dealtWords, type AskedWord } from './boardWord';
import { LetterBoard, wordMarks } from './LetterBoard';
import { buildGrid, writtenOn, type Cell, type HiddenWord } from './wordGrid';

/** The words of a training hidden among letters: each one found tells what it means. */
export default function WordSearchGame({ module, score, onProgress, onFinish }: BoardProps) {
  const level = levelOf(module);
  const [words] = useState(() => dealtWords(module, limits.hiddenWords));
  const [grid] = useState(() => buildGrid(words.map(({ word }) => word), level));
  // a word that found no room on the board is not asked for
  const asked = words.filter(({ word }) => grid.hidden.some(item => item.word === word));
  const [found, setFound] = useState<HiddenWord[]>([]);
  /** The word somebody asked for help with: its first letter stays lit until it is found. */
  const [hinted, setHinted] = useState<string | null>(null);
  const [turn, setTurn] = useState(0);
  const [last, setLast] = useState<AskedWord | 'none' | 'hint' | null>(null);
  const finishLater = useLastMoment();
  const left = asked.filter(({ word }) => !found.some(item => item.word === word));
  /** Which of them the help is about: at the hard level, the one whose meaning is on the screen. */
  const wanted: AskedWord | undefined = left[turn % left.length];
  const lit = left.some(({ word }) => word === hinted) ? grid.hidden.find(({ word }) => word === hinted) : undefined;
  // at the hard level the word of the help is not said: only what it means is on the screen
  const helpedWord = level === 'Hard' ? undefined : asked.find(({ word }) => word === hinted);
  const helped = helpedWord ? `A letra acesa é a primeira de ${helpedWord.shown}.` : 'A letra acesa começa a palavra descrita acima.';

  useEffect(() => { onProgress({ done: found.length, total: asked.length, label: 'palavras' }); }, [found.length, asked.length, onProgress]);

  function take(from: Cell, to: Cell) {
    const written = writtenOn(grid, from, to);
    const word = left.find(item => written.includes(item.word));
    if (!word) { score.miss(); setLast('none'); return false; }
    score.hit(100, 'snap');
    setFound([...found, { word: word.word, from, to }]); setLast(word);
    // what the last word means is read before the result covers it
    if (left.length === 1) finishLater(() => onFinish(resultOf(score, level)), 1800);
    return true;
  }

  function help() {
    if (!wanted) return;
    // its letter is already lit: being told again costs nothing
    if (hinted !== wanted.word) { score.miss('flip'); setHinted(wanted.word); }
    setLast('hint');
  }

  return <div className={cn('my-auto grid gap-3 px-4 pb-5 @lg:px-6 @lg:pb-6 [grid-template-areas:"words""board""talk"]',
    '@2xl:grid-cols-[minmax(0,1fr)_17rem] @2xl:grid-rows-[auto_1fr] @2xl:gap-x-5 @2xl:[grid-template-areas:"board_words""board_talk"]')}>
    <div className="grid content-start gap-2 [grid-area:words]">
      {level === 'Hard' && wanted && <WordClue onNext={left.length > 1 ? () => setTurn(turn + 1) : undefined} word={wanted} />}
      <ul aria-label="Palavras" className="m-0 flex list-none flex-wrap content-start gap-1.5 p-0">
        {asked.map(({ word, shown }) => {
          const place = found.findIndex(item => item.word === word);
          if (level === 'Hard' && place < 0) return null;
          return <li className={cn('inline-flex min-h-8 items-center gap-1.5 rounded-full px-3 text-base leading-tight font-semibold text-white', place < 0 ? 'bg-white/10 ring-1 ring-white/15 ring-inset' : wordMarks[place % wordMarks.length].name)} key={word}>
            {place >= 0 && <Check aria-label="Achada" className="size-4 shrink-0" role="img" strokeWidth={3} />}<span data-no-translate>{shown}</span>
          </li>;
        })}
      </ul>
    </div>
    <div className="mx-auto w-[min(100%,max(17rem,100dvh-25rem))] [grid-area:board] @2xl:w-[min(100%,max(17rem,100dvh-13rem))]">
      <LetterBoard found={found} grid={grid} hinted={lit?.from ?? null} onLine={take} />
    </div>
    <div className="flex min-h-14 items-center justify-between gap-3 [grid-area:talk] @2xl:flex-col @2xl:items-stretch @2xl:justify-start">
      <GameMessage onStage tone={last === 'none' ? 'bad' : last && last !== 'hint' ? 'good' : 'neutral'}>
        {last === null ? 'Arraste por cima de cada palavra.' : last === 'none' ? 'Essas letras não formam uma palavra da lista.'
          : last === 'hint' ? helped : <span data-no-translate>{`${last.shown}: ${last.hint}`}</span>}
      </GameMessage>
      <button className={cn(stageButton.quiet, 'min-h-11 shrink-0', left.length === 0 && 'invisible')} onClick={help} type="button"><Lightbulb aria-hidden="true" className="size-4" />Dica</button>
    </div>
  </div>;
}

/** At the hard level nobody says the word: only what it means, one at a time. */
function WordClue({ word: { hint, word }, onNext }: { word: AskedWord; /** Absent when it is the last one. */ onNext?: () => void }) {
  return <div className="flex items-center gap-2 rounded-2xl bg-white/8 py-2 pr-2 pl-4 ring-1 ring-white/14 ring-inset">
    <p className="m-0 min-w-0 flex-1 text-base leading-snug text-white"><span data-no-translate>{hint}</span> <span className="whitespace-nowrap text-white/70">{`(${word.length} letras)`}</span></p>
    {onNext && <button aria-label="Ver outra palavra" className="m-0 grid size-11 shrink-0 cursor-pointer place-items-center rounded-full border-0 bg-transparent p-0 text-white/80 hover:bg-white/10 focus-visible:outline-2 focus-visible:outline-signal"
      onClick={onNext} type="button"><RefreshCw aria-hidden="true" className="size-5" /></button>}
  </div>;
}
