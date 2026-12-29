import { useEffect, useRef, useState } from 'react';
import { cn } from '@/lib/utils';
import { CarryArea } from '../CarryArea';
import { AnswerClock, hardSeconds, levelOf, useAnswerClock } from '../difficulty';
import { resultOf, type BoardProps, type GameReview } from '../gameKit';
import { GameMessage } from '../GameMessage';
import { NextButton } from '../NextButton';
import { play } from '../sound';
import { boardFoot, footButton } from '../stageLooks';
import { GapCard } from './GapCard';
import { dealGaps, isSameWord } from './gapSentence';
import { CarriedWord, WordTile } from './WordTile';

/** What `answer` is when the time of the sentence ran out: no word was chosen. */
const timedOut = '';

/** A sentence of the training with a word missing, and the words to put back in it. */
export default function FillGapGame({ module, score, onProgress, onFinish }: BoardProps) {
  const level = levelOf(module);
  const [rounds] = useState(() => dealGaps(module.content?.items ?? [], level));
  const [index, setIndex] = useState(0);
  const [answer, setAnswer] = useState<string | null>(null);
  const [carried, setCarried] = useState<string | null>(null);
  const review = useRef<GameReview[]>([]);
  const { before, word, after, offered } = rounds[index];
  const answered = answer !== null;
  const right = answered && isSameWord(answer, word);
  const isLast = index === rounds.length - 1;

  useEffect(() => { onProgress({ done: index + (answered ? 1 : 0), total: rounds.length, label: 'frases', counted: true, timed: level === 'Hard' }); }, [index, answered, rounds.length, level, onProgress]);

  function choose(chosen: string) {
    if (answered) return false;
    const isRight = isSameWord(chosen, word);
    setAnswer(chosen);
    if (isRight) score.hit(100, 'snap');
    else { score.miss(); review.current.push({ asked: `${before}____${after}`, right: word }); }
    return isRight;
  }
  const clock = useAnswerClock(level === 'Hard' ? hardSeconds.question : null, index, !answered, () => choose(timedOut));

  function next() {
    if (isLast) { onFinish(resultOf(score, level, { review: review.current })); return; }
    setIndex(index + 1); setAnswer(null);
  }

  const wordOf = (id: string) => offered[Number(id.slice(id.indexOf('-') + 1))];
  return <CarryArea carried={carried !== null && <CarriedWord text={carried} />} onDrop={({ id, place }) => place !== null && choose(wordOf(id))}
    onPick={id => { setCarried(id === null ? null : wordOf(id)); if (id !== null) play('tap'); }}>
    <div className="flex flex-1 flex-col gap-4 px-4 pb-5 @lg:px-6 @lg:pb-6">
      <AnswerClock left={clock} total={hardSeconds.question} />
      <GapCard after={after} before={before} key={index} number={index + 1} open={!answered} total={rounds.length} word={word} />
      {/* the question stays by the words it is about; what the answer was worth goes to the foot, with the way forward */}
      <p className="m-0 text-center text-base font-semibold text-white/85">Qual palavra completa a frase?</p>
      <div aria-label="Palavras" className="flex min-h-14 flex-wrap justify-center gap-2.5" role="group">
        {offered.map((text, place) => <WordTile id={`word-${place}`} key={text} onChoose={() => choose(text)} text={text}
          state={!answered ? 'idle' : right && text === answer ? 'gone' : text === answer ? 'wrong' : 'dim'} />)}
      </div>
      <div className={cn(boardFoot, 'min-h-12')}>
        <GameMessage onStage tone={right ? 'good' : 'bad'}>
          {!answered ? '' : right ? 'Isso mesmo!' : answer === timedOut ? `O tempo acabou. A palavra certa é: ${word}` : `A palavra certa é: ${word}`}
        </GameMessage>
        {answered && <NextButton className={footButton} onClick={next}>{isLast ? 'Ver resultado' : 'Próxima frase'}</NextButton>}
      </div>
    </div>
  </CarryArea>;
}
