import { Check, Gamepad2 } from 'lucide-react';
import type { CSSProperties } from 'react';
import { cn } from '@/lib/utils';
import type { DayPlaylistGame } from './dayLessons';
import { checkIcon, copy, currentItem, doneMark, item, itemTitle, kindMark, mark, meta, otherItem, row } from './playlistStyles';

/** A game in the list of the day: one tap plays it. */
export function DayGameRow({ game, place, current, busy, onStart }: {
  game: DayPlaylistGame;
  /** Its place in the list, for the order the rows come in. */
  place: number;
  current: boolean;
  busy: boolean;
  onStart?: (gameId: string) => void;
}) {
  return (
    <li className={row} style={{ '--i': place } as CSSProperties}>
      <button
        aria-current={current ? 'step' : undefined}
        aria-label={`Jogo: ${game.title} · ${game.outcome === 'completed' ? 'Concluído' : game.outcome === 'skipped' ? 'Pulado' : 'Jogar'}`}
        className={cn(item, current ? currentItem : otherItem)}
        disabled={busy || !onStart}
        onClick={() => onStart?.(game.id)}
        type="button"
      >
        <span aria-hidden="true" className={cn(mark, game.outcome === 'completed' ? doneMark : 'bg-gold-40 text-gold-521')}>
          {game.outcome === 'completed' ? <Check className={checkIcon} /> : <Gamepad2 className="size-[1.1rem] stroke-[2.25]" />}
        </span>
        <span className={copy}>
          <span className={itemTitle} data-no-translate>{game.title}</span>
          <span className={meta}>
            <Gamepad2 aria-hidden="true" className={kindMark} />
            Jogo
            <span aria-hidden="true">·</span>
            {game.outcome === 'completed' ? 'Concluído' : game.outcome === 'skipped' ? 'Pulado, toque para jogar' : 'Toque para jogar'}
          </span>
        </span>
      </button>
    </li>
  );
}
