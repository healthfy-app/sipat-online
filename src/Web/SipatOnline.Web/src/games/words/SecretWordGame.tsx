import { useEffect, useRef, useState } from 'react';
import { Lightbulb } from 'lucide-react';
import { limits } from '@/lib/limits';
import { cn } from '@/lib/utils';
import { levelOf } from '../difficulty';
import { resultOf, type BoardProps, type GameReview } from '../gameKit';
import { GameMessage } from '../GameMessage';
import { NextButton } from '../NextButton';
import { play } from '../sound';
import { footButton } from '../stageLooks';
import { boardWord, dealtWords } from './boardWord';
import { SecretLetters } from './SecretLetters';

/** The wrong letters a word stands, a light for each. The server's ceiling (GameScoreCeiling) counts on them and on what each is worth. */
const lightsOf = { Easy: 6, Medium: 6, Hard: 4 } as const;
const lightPoints = 10;
/** Where everybody already looks for a letter. */
const keyRows = ['qwertyuiop', 'asdfghjkl', 'zxcvbnm'].map(row => [...row.toUpperCase()]);

/** What a word means, and the word to find out letter by letter before the lights go out. */
export default function SecretWordGame({ module, score, onProgress, onFinish }: BoardProps) {
  const level = levelOf(module);
  const [words] = useState(() => dealtWords(module, limits.guessedWords));
  const [index, setIndex] = useState(0);
  const [tried, setTried] = useState<string[]>([]);
  const review = useRef<GameReview[]>([]);
  const { word, shown, hint } = words[index];
  const opened = (letters: string[]) => level === 'Easy' ? [word[0], ...letters] : letters;
  const isWhole = (letters: string[]) => [...word].every(letter => letters.includes(letter));
  const open = opened(tried);
  const lights = lightsOf[level] - tried.filter(letter => !word.includes(letter)).length;
  const solved = isWhole(open);
  const over = solved || lights === 0;
  const isLast = index === words.length - 1;

  useEffect(() => { onProgress({ done: index + (over ? 1 : 0), total: words.length, label: 'palavras', counted: true }); }, [index, over, words.length, onProgress]);

  function guess(letter: string) {
    if (over || open.includes(letter)) return;
    const letters = [...tried, letter];
    setTried(letters);
    if (isWhole(opened(letters))) { score.hit(100); score.bonus(lights * lightPoints); }
    else if (word.includes(letter)) play('snap');
    else if (lights > 1) play('miss');
    else { score.miss(); review.current.push({ asked: hint, right: shown }); }
  }

  function next() {
    if (isLast) { onFinish(resultOf(score, level, { review: review.current })); return; }
    setIndex(index + 1); setTried([]);
  }

  useEffect(() => {
    function onKey(event: KeyboardEvent) {
      if (event.altKey || event.ctrlKey || event.metaKey || event.key.length !== 1) return;
      const letter = boardWord(event.key);
      if (letter) guess(letter);
    }
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  });

  return <div className="flex flex-1 flex-col items-center gap-4 px-3 pb-5 @lg:px-6 @lg:pb-6">
    <div className="grid w-full grid-cols-1 gap-3 rounded-3xl bg-white p-5 text-center text-forest-deep shadow-[0_24px_48px_-28px_rgb(0_0_0/85%)] @lg:p-7">
      <p className="m-0 text-sm font-bold tracking-[0.06em] text-ink-quiet uppercase">{`Palavra ${index + 1} de ${words.length}`}</p>
      <h4 className="m-0 font-display text-xl leading-snug font-bold text-balance @lg:text-2xl" data-no-translate>{hint}</h4>
      <SecretLetters open={open} over={over} shown={shown} solved={solved} />
    </div>
    <div aria-label={`${lights} de ${lightsOf[level]} luzes acesas`} className="flex gap-1.5" role="img">
      {Array.from({ length: lightsOf[level] }, (_, place) => <Lightbulb aria-hidden="true" fill={place < lights ? 'currentColor' : 'none'} key={place} strokeWidth={1.5}
        className={cn('size-7 transition-[color,filter] duration-300', place < lights ? 'text-signal drop-shadow-[0_0_10px_--alpha(var(--color-signal)/70%)]' : 'text-white/25')} />)}
    </div>
    {/* what the lights are for is said under them, while there is something to lose */}
    <div className="px-2 text-center text-balance">
      <GameMessage onStage tone={solved ? 'good' : over ? 'bad' : 'neutral'}>
        {solved ? 'Descobriu!' : over ? `As luzes apagaram. A palavra era ${shown}.` : lights === 1 ? 'Resta 1 luz. Mais uma letra errada e a palavra se perde.' : `Restam ${lights} luzes. Cada letra errada apaga uma.`}
      </GameMessage>
    </div>
    {/* the letters at the foot of the frame, where the thumbs are; the way forward takes their place */}
    <div className="mt-auto grid min-h-40 w-full max-w-xl content-end">
      {over ? <NextButton className={cn(footButton, '@lg:min-w-52 @lg:justify-self-center')} onClick={next}>{isLast ? 'Ver resultado' : 'Próxima palavra'}</NextButton>
        : <div aria-label="Letras" className="grid gap-1.5" role="group">
          {keyRows.map(row => <div className="flex justify-center gap-1 @lg:gap-1.5" key={row[0]}>
            {row.map(letter => <LetterKey isIn={word.includes(letter)} key={letter} letter={letter} onPress={() => guess(letter)} used={open.includes(letter)} />)}
          </div>)}
        </div>}
    </div>
  </div>;
}

function LetterKey({ letter, used, isIn, onPress }: { letter: string; used: boolean; isIn: boolean; onPress: () => void }) {
  return <button aria-label={!used ? letter : isIn ? `${letter}, tem na palavra` : `${letter}, não tem na palavra`} disabled={used} onClick={onPress} type="button"
    className={cn('m-0 grid min-h-12 min-w-0 max-w-12 flex-1 cursor-pointer place-items-center rounded-lg border-0 p-0 font-display text-lg font-bold transition-[background-color,scale] duration-150',
      'active:scale-[0.93] focus-visible:outline-3 focus-visible:outline-offset-2 focus-visible:outline-signal disabled:cursor-default',
      !used ? 'bg-white text-forest-deep hover:bg-signal' : isIn ? 'bg-mint text-forest-deep' : 'bg-white/8 text-white/40')}>{letter}</button>;
}
