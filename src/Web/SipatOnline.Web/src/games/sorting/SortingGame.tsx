import { useEffect, useRef, useState } from 'react';
import { limits } from '@/lib/limits';
import { cn } from '@/lib/utils';
import { CarryArea } from '../CarryArea';
import { AnswerClock, hardSeconds, levelOf, useAnswerClock } from '../difficulty';
import { resultOf, shuffled, type BoardProps, type GameReview } from '../gameKit';
import { GameMessage } from '../GameMessage';
import { play } from '../sound';
import { boxLooks } from './boxLooks';
import { CarriedCard, SortingCard } from './SortingCard';
import { SortingBox } from './SortingBox';

/** What a card in its group is worth: less than an answer, for there are more of them (GameScoreCeiling). */
const cardPoints = 60;
/** What `answer` is when the time of the card ran out: no box was chosen. */
const timedOut = -1;

/** One card at a time, taken to the box it belongs in. */
export default function SortingGame({ module, score, onProgress, onFinish }: BoardProps) {
  const groups = module.content?.groups ?? [];
  const level = levelOf(module);
  const looks = boxLooks(groups.map(({ label }) => label));
  const [cards] = useState(() => {
    const all = groups.flatMap(({ items }, group) => items.map(text => ({ text, group })));
    return shuffled(all.length).slice(0, limits.dealtCards).map(place => {
      // the easy level leaves the right box and one more
      const others = shuffled(groups.length).filter(group => group !== all[place].group);
      return { ...all[place], closed: level === 'Easy' ? others.slice(1) : [] };
    });
  });
  const [index, setIndex] = useState(0);
  const [answer, setAnswer] = useState<number | null>(null);
  const [kept, setKept] = useState<number[]>([]);
  const [isCarried, setCarried] = useState(false);
  const review = useRef<GameReview[]>([]);
  const timer = useRef<number | undefined>(undefined);
  useEffect(() => () => window.clearTimeout(timer.current), []);
  const card = cards[index];
  const answered = answer !== null;
  const right = answer === card.group;

  useEffect(() => { onProgress({ done: index + (answered ? 1 : 0), total: cards.length, label: 'cartas', timed: level === 'Hard' }); }, [index, answered, cards.length, level, onProgress]);

  function choose(group: number) {
    if (answered || card.closed.includes(group)) return false;
    const isRight = group === card.group;
    setAnswer(group);
    if (isRight) { score.hit(cardPoints, 'snap'); setKept([...kept, group]); }
    else { score.miss(); review.current.push({ asked: card.text, right: groups[card.group].label }); }
    // a miss stays longer: there is something to read, and nobody is hurried through it
    timer.current = window.setTimeout(() => {
      if (index === cards.length - 1) onFinish(resultOf(score, level, { review: review.current }));
      else { setIndex(index + 1); setAnswer(null); }
    }, isRight ? 650 : 3200);
    return isRight;
  }
  const clock = useAnswerClock(level === 'Hard' ? hardSeconds.card : null, index, !answered, () => choose(timedOut));

  useEffect(() => {
    function onKey(event: KeyboardEvent) {
      const place = Number(event.key) - 1;
      if (place >= 0 && place < groups.length && !event.altKey && !event.ctrlKey && !event.metaKey) choose(place);
    }
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  });

  return <CarryArea carried={isCarried && <CarriedCard text={card.text} />} onDrop={({ place }) => place !== null && choose(Number(place.slice(place.indexOf('-') + 1)))}
    onPick={id => { setCarried(id !== null); if (id !== null) play('tap'); }}>
    <div className="flex flex-1 flex-col gap-4 px-4 pb-6 @lg:px-6">
      {clock !== null && <div className="mx-auto w-full max-w-sm"><AnswerClock left={clock} total={hardSeconds.card} /></div>}
      {/* the card in the middle of what is left of the frame, and the boxes at its foot, where the thumb is */}
      <div className="my-auto grid gap-4">
        <SortingCard behind={cards.length - 1 - index} state={!answered ? 'idle' : right ? 'right' : 'wrong'} text={card.text} turn={index} />
        <div className="mt-2 text-center">
          <GameMessage onStage tone={!answered ? 'neutral' : right ? 'good' : 'bad'}>
            {!answered ? 'Em qual caixa ela vai?' : right ? 'Isso mesmo!'
              : answer === timedOut ? `O tempo acabou. O certo é: ${groups[card.group].label}` : `O certo é: ${groups[card.group].label}`}
          </GameMessage>
        </div>
      </div>
      <div aria-label="Caixas" className={cn('grid gap-3 @lg:gap-4', groups.length === 3 ? 'grid-cols-3' : groups.length === 4 ? 'grid-cols-2 @lg:grid-cols-4' : 'grid-cols-2')} role="group">
        {groups.map(({ label }, place) => <SortingBox answered={answered} closed={card.closed.includes(place)} isRight={answered && place === card.group} key={place}
          kept={kept.filter(group => group === place).length} label={label} look={looks[place]} onChoose={() => choose(place)} place={place} />)}
      </div>
    </div>
  </CarryArea>;
}
