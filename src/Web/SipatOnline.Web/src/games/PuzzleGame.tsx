import { useEffect, useMemo, useRef, useState, type CSSProperties } from 'react';
import { Eye, ImageOff } from 'lucide-react';
import { usePicture } from '@/pictures/usePicture';
import { cn } from '@/lib/utils';
import { CarryArea, type Drop } from './CarryArea';
import { levelOf } from './difficulty';
import { resultOf, shuffled, type BoardProps } from './gameKit';
import { GameMessage } from './GameMessage';
import { cutPicture, drawLines } from './puzzle/cut';
import { LoosePiece } from './puzzle/PiecePicture';
import { PuzzleBoard, type Landed, type Refused } from './puzzle/PuzzleBoard';
import { PuzzleTray } from './puzzle/PuzzleTray';
import { play } from './sound';
import { stageButton } from './stageLooks';
import { useLastMoment } from './useLastMoment';

/** Of the covers of the videos, which most puzzles are made of: what a picture is taken for until it says its own. */
const usualRatio = 16 / 9;
/** A very wide or a very tall picture loses its ends, so that its pieces can be held. */
const holdable = (ratio: number) => Math.min(Math.max(ratio, 0.75), 2);
/**
 * With the tray under the board, on a phone, the two share what the screen has left over the rest of the frame
 * (--rest), so that every piece is in sight without scrolling; the tray is about 1.2 times as tall as the board.
 */
const stacked = 'w-[min(100%,max(13rem,(100dvh-var(--rest))*var(--ratio)*0.45))]';

/** A picture to put together again: pieces that fit into each other, taken from the tray to their place. */
export default function PuzzleGame({ module, score, onProgress, onFinish }: BoardProps) {
  const level = levelOf(module);
  // one row and column less or more than what the game was made with
  const columns = Math.max(2, (module.content?.columns ?? 2) + (level === 'Easy' ? -1 : level === 'Hard' ? 1 : 0));
  const size = columns ** 2;
  const imageUrl = module.content?.imageUrl ?? '';
  const picture = usePicture(imageUrl);
  const ratio = holdable(picture.ratio ?? usualRatio);
  const [lines] = useState(() => drawLines(size));
  const cut = useMemo(() => cutPicture(columns, ratio, lines), [columns, ratio, lines]);
  const [pieces] = useState(() => shuffled(size));
  const [landed, setLanded] = useState<Landed[]>([]);
  const [refused, setRefused] = useState<Refused | null>(null);
  const [chosen, setChosen] = useState<number | null>(null);
  const [carried, setCarried] = useState<{ piece: number; width: number } | null>(null);
  const [shown, setShown] = useState(false);
  const [message, setMessage] = useState<{ text: string; tone: 'neutral' | 'good' | 'bad' }>({ text: '', tone: 'neutral' });
  const board = useRef<HTMLDivElement>(null);
  const tray = useRef<HTMLDivElement>(null);
  const finishLater = useLastMoment();
  const whole = landed.length === size;

  useEffect(() => { onProgress({ done: landed.length, total: size, label: 'peças' }); }, [landed.length, size, onProgress]);

  // played by the keys, the focus goes to the next move: the board with a piece in hand, the tray without one
  const byKeys = useRef(false);
  useEffect(() => {
    if (!byKeys.current) return;
    byKeys.current = false;
    (chosen === null ? tray : board).current?.querySelector<HTMLElement>('button:enabled')?.focus();
  }, [chosen]);

  function put(piece: number, place: number, from: Landed['from']) {
    if (piece !== place) {
      score.miss();
      setRefused(last => ({ place, time: (last?.time ?? 0) + 1 }));
      setMessage({ text: 'Essa peça não encaixa aí.', tone: 'bad' });
      return;
    }
    score.hit(100, 'snap');
    setLanded([...landed, { piece, from }]); setChosen(null);
    if (landed.length + 1 < size) { setMessage({ text: 'Peça encaixada!', tone: 'good' }); return; }
    setMessage({ text: 'A imagem está completa!', tone: 'good' });
    finishLater(() => onFinish(resultOf(score, level)), 900);
  }

  function choose(piece: number, keys: boolean) {
    byKeys.current = keys;
    if (chosen !== piece) play('tap');
    setShown(false); setChosen(chosen === piece ? null : piece);
    setMessage({ text: chosen === piece ? '' : 'Agora toque no lugar dela.', tone: 'neutral' });
  }

  function place(at: number, keys: boolean) {
    if (chosen === null) { setMessage({ text: 'Primeiro escolha uma peça.', tone: 'neutral' }); return; }
    byKeys.current = keys;
    put(chosen, at, { x: 0, y: 0 });
  }

  function pick(id: string | null) {
    if (id !== null) { setChosen(null); setShown(false); play('tap'); }
    setCarried(id === null ? null : { piece: numberOf(id), width: board.current?.getBoundingClientRect().width ?? 0 });
  }

  function drop({ id, place: at, from }: Drop) {
    if (at === null) return false;
    put(numberOf(id), numberOf(at), from);
    return id.endsWith(at.slice(at.indexOf('-')));
  }

  // pieces of nothing cannot be told apart: the picture comes first
  if (picture.isLost) return <div className="grid justify-items-center gap-4 px-5 pt-3 pb-8 text-center" role="alert">
    <ImageOff aria-hidden="true" className="size-10 text-white/70" />
    <p className="m-0 max-w-md font-display text-xl leading-snug font-bold text-balance">A imagem deste jogo não abriu.</p>
    <p className="m-0 text-base text-white/80">Confira a internet e tente de novo.</p>
    <button className={stageButton.gold} onClick={picture.retry} type="button">Tentar de novo</button>
  </div>;

  // the piece in the hand has the size it takes on the board
  const inHand = carried && <div className="absolute top-1/2 left-1/2 -translate-1/2" style={{ width: carried.width / columns * (1 + cut.margin * 2 / cut.width) }}>
    <LoosePiece cut={cut} imageUrl={imageUrl} piece={carried.piece} />
  </div>;

  return <CarryArea carried={inHand} onDrop={drop} onPick={pick}>
    <div className="my-auto flex flex-col items-center gap-4 px-4 pb-5 @lg:px-6 @lg:pb-6 @2xl:flex-row @2xl:gap-5" style={{ '--ratio': ratio, '--rest': level === 'Hard' ? '14.75rem' : '18.25rem' } as CSSProperties}>
      <div className={cn(stacked, 'shrink-0 @2xl:w-[min(60%,max(14rem,(100dvh-15rem)*var(--ratio)))]')}>
        <PuzzleBoard choosing={chosen !== null} cut={cut} faint={level === 'Easy'} imageUrl={imageUrl} landed={landed} onPlace={place} ref={board} refused={refused} shown={shown} whole={whole} />
      </div>
      <div className="grid w-full min-w-0 content-start justify-items-center gap-3 text-center @2xl:flex-1 @2xl:justify-items-stretch @2xl:text-left">
        <GameMessage onStage tone={message.tone}>{message.text || 'Arraste cada peça para o lugar dela.'}</GameMessage>
        <div className={cn(stacked, '@2xl:w-full')}>
          <PuzzleTray chosen={chosen} cut={cut} imageUrl={imageUrl} onChoose={choose} pieces={pieces} ref={tray} used={landed.map(({ piece }) => piece)} />
        </div>
        {level !== 'Hard' && <button aria-pressed={shown} className={cn(stageButton.quiet, 'min-h-11 justify-self-center', shown && 'bg-white/20', whole && 'invisible')}
          onBlur={() => setShown(false)} onClick={() => setShown(!shown)} type="button"><Eye aria-hidden="true" className="size-4" />Ver imagem</button>}
      </div>
    </div>
  </CarryArea>;
}

const numberOf = (id: string) => Number(id.slice(id.indexOf('-') + 1));
