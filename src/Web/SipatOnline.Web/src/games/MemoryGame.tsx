import { useEffect, useEffectEvent, useRef, useState } from 'react';
import { cn } from '@/lib/utils';
import { shuffled, starsFor, type BoardProps } from './gameKit';
import { GameMessage } from './GameMessage';
import { levelOf } from './difficulty';
import { MemoryCard } from './memory/MemoryCard';
import { play } from './sound';
import { useLastMoment } from './useLastMoment';

/** The whole table on the screen at once: more cards, narrower ones; and room for the longest text of them. */
function tableOf(cards: number, longest: number) {
  if (longest > 70) return 'grid-cols-2 auto-rows-[11rem] @lg:grid-cols-3';
  if (cards <= 4) return 'grid-cols-2 auto-rows-[9rem] @lg:grid-cols-4';
  if (cards <= 12) return cn('grid-cols-3 auto-rows-[8rem]', cards === 8 || cards === 12 ? '@lg:grid-cols-4' : cards === 10 ? '@lg:grid-cols-5' : '');
  return cn(longest > 24 ? 'grid-cols-3 auto-rows-[8rem]' : 'grid-cols-4 auto-rows-[6.75rem]', '@lg:grid-cols-6 @lg:auto-rows-[7rem]');
}

/** Cards turned down, two of each pair: one says what the other completes. */
export default function MemoryGame({ module, score, onProgress, onFinish }: BoardProps) {
  const pairs = module.content?.pairs ?? [];
  // of a pair with a picture only the second card is read
  const longest = Math.max(0, ...pairs.flatMap(({ first, second, imageUrl }) => imageUrl ? [second.length] : [first.length, second.length]));
  const pictured = pairs.some(({ imageUrl }) => imageUrl);
  const [cards] = useState(() => shuffled(pairs.length * 2));
  const [revealed, setRevealed] = useState<number[]>([]);
  /** The pairs, in the order they were found. */
  const [found, setFound] = useState<number[]>([]);
  const [shaking, setShaking] = useState<number[]>([]);
  const [moves, setMoves] = useState(0);
  const [message, setMessage] = useState<{ text: string; tone: 'neutral' | 'good' | 'bad' }>({ text: '', tone: 'neutral' });
  const finishLater = useLastMoment();
  const level = levelOf(module);
  // the easy level shows every card for a moment before the game starts
  const [peeking, setPeeking] = useState(level === 'Easy');
  useEffect(() => {
    if (!peeking) return;
    const timer = window.setTimeout(() => setPeeking(false), 4000);
    return () => window.clearTimeout(timer);
  }, [peeking]);
  const revealedRef = useRef<number[]>([]);
  const foundRef = useRef<number[]>([]);

  useEffect(() => { onProgress({ done: found.length, total: pairs.length, label: 'pares' }); }, [found.length, pairs.length, onProgress]);

  /** The two cards were seen: they stay, or they turn back. */
  const settle = useEffectEvent((isPair: boolean) => {
    if (isPair) {
      const number = Math.floor(revealed[0] / 2);
      foundRef.current = [...foundRef.current, number];
      setFound(foundRef.current);
      score.hit(200);
      const pair = pairs[number];
      setMessage({ text: `Par encontrado: ${pair?.first} + ${pair?.second}.`, tone: 'good' });
      if (foundRef.current.length === pairs.length) {
        const { score: points, hits, misses } = score.current();
        // Memory always has some misses; judge by moves against the perfect run instead.
        const extra = Math.max(0, misses - pairs.length);
        // the last pair is read before the result covers it
        finishLater(() => onFinish({ score: points, hits, misses, stars: starsFor(pairs.length, extra, level) }), 900);
      }
    } else {
      score.miss();
      setMessage({ text: 'Essas cartas não formam um par. Tente novamente.', tone: 'bad' });
    }
    setShaking([]);
    revealedRef.current = []; setRevealed([]);
  });

  useEffect(() => {
    if (revealed.length !== 2) return;
    const [first, second] = revealed;
    const isPair = Math.floor(first / 2) === Math.floor(second / 2);
    if (!isPair) setShaking(revealed);
    const timer = window.setTimeout(() => settle(isPair), isPair ? 550 : level === 'Hard' ? 450 : 900);
    return () => window.clearTimeout(timer);
  }, [revealed, level]);

  function turn(card: number) {
    if (peeking || revealedRef.current.length >= 2 || revealedRef.current.includes(card) || foundRef.current.includes(Math.floor(card / 2))) return;
    play('flip');
    revealedRef.current = [...revealedRef.current, card];
    setRevealed(revealedRef.current);
    if (revealedRef.current.length === 2) setMoves(value => value + 1);
  }

  return <div className="grid gap-3 px-4 pb-5 @lg:px-6 @lg:pb-6">
    <div className="flex items-start justify-between gap-3">
      <GameMessage onStage tone={message.tone}>{message.text || (peeking ? 'Guarde na memória: as cartas já vão virar.' : pictured ? 'Junte cada foto com o texto dela.' : 'Ache a carta que completa cada uma.')}</GameMessage>
      <p className="m-0 shrink-0 text-base text-white/75 tabular-nums">{moves} {moves === 1 ? 'jogada' : 'jogadas'}</p>
    </div>
    <p className="sr-only">{found.length} de {pairs.length} pares encontrados</p>
    <div className={cn('grid gap-2 [perspective:1100px] @lg:gap-3', tableOf(cards.length, longest))}>
      {cards.map((card, position) => {
        const number = Math.floor(card / 2);
        const place = found.indexOf(number);
        const open = peeking || revealed.includes(card) || place >= 0;
        return <MemoryCard disabled={open || revealed.length === 2} first={card % 2 === 0} found={place >= 0 ? place + 1 : null} key={card} onTurn={() => turn(card)}
          open={open} picture={card % 2 === 0 ? pairs[number]?.imageUrl ?? null : null} place={position + 1} plain={card % 2 === 1 && !!pairs[number]?.imageUrl}
          shaking={shaking.includes(card)} text={(card % 2 === 0 ? pairs[number]?.first : pairs[number]?.second) ?? ''} wordy={longest > 40} />;
      })}
    </div>
  </div>;
}
