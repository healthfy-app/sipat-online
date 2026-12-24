import type { Entry } from './rankingEntry';
import { MoreDots, RankingRow } from './RankingRow';

/** The ones after the podium, with the dots that open more wherever positions were jumped. */
export function RankingList({ rows, podium, best, mine, people, ranked, reduced, more }: {
  rows: Entry[];
  podium: Entry[];
  best: number;
  mine: string;
  people: boolean;
  ranked: number;
  reduced: boolean;
  more?: (after: number) => void;
}) {
  return <ol aria-label={podium.length ? 'Demais colocados' : 'Colocados'} className="m-0 list-none overflow-hidden rounded-3xl bg-white p-0 py-1.5 text-(--rank-ink) shadow-[0_28px_56px_-30px_rgb(0_0_0/80%)]">
    {rows.map((entry, index) => {
      const previous = index === 0 ? podium[podium.length - 1] : rows[index - 1];
      const jumped = !!previous && entry.position !== previous.position + 1;
      return <RankingRow best={best} entry={entry} first={index === 0} index={index} jumped={jumped} key={entry.key} mine={mine} more={more && previous ? () => more(previous.position) : undefined} people={people} reduced={reduced} />;
    })}
    {/* more people below the last one shown */}
    {more && rows.length > 0 && rows[rows.length - 1].position < ranked && <MoreDots onClick={() => more(rows[rows.length - 1].position)} />}
  </ol>;
}
