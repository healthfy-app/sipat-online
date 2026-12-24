import { RefreshCw } from 'lucide-react';
import type { ParticipantRanking } from '@/api';
import { cn } from '@/lib/utils';
import { Board } from './Board';
import { RankingMessage, RankingSkeleton } from './RankingMessage';
import { ActionButton } from './Stage';

/** The list side of the ranking: the board, or why there is none. */
export function RankingStandings({ data, error, loading, reload, reduced, more }: {
  data: ParticipantRanking | null;
  error: string;
  loading: boolean;
  reload: () => void;
  reduced: boolean;
  more?: (after: number) => void;
}) {
  return <section aria-busy={loading} aria-label="Classificação" className="min-w-0 max-lg:order-5">
    {error && <RankingMessage action={<ActionButton onClick={reload}><RefreshCw aria-hidden="true" className="size-4" />Tentar de novo</ActionButton>}
      text={error} title="O ranking não abriu" />}
    {data?.visible === false && <RankingMessage text="A empresa ainda não abriu o ranking. Seus pontos continuam sendo contados nos jogos que valem."
      title="Ranking fechado" />}
    {!data && !error && <RankingSkeleton />}
    {data && data.visible !== false && <div className={cn('transition-opacity duration-200', loading && 'opacity-60')}><Board more={more} ranking={data} reduced={reduced} /></div>}
  </section>;
}
