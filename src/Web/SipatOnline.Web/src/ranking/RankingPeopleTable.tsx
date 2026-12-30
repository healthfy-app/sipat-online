import type { CompanyRanking, RankingPeopleColumn } from '@/api';
import { SortHead, type Sort } from '@/components/ui/sort';
import { cn } from '@/lib/utils';
import { Panel, Place } from './RankingParts';
import { whole } from '@/lib/format';

/** One page of the people of the ranking. The order is the server's: a title asks for another, of the whole list. */
export default function RankingPeopleTable({ people, loading, sort }: { people: CompanyRanking['people']; loading: boolean; sort: Sort<RankingPeopleColumn> }) {
  return (
    <Panel className={cn('transition-opacity', loading && 'opacity-60')}>
    <table className="m-0 w-full min-w-[40rem] border-collapse text-sm">
      <thead><tr className="text-left text-[0.6875rem] font-semibold tracking-[0.06em] text-muted-foreground uppercase [&>th]:px-4 [&>th]:py-2.5">
        <SortHead column="position" sort={sort}>Posição</SortHead><SortHead column="name" sort={sort}>Colaborador</SortHead><SortHead column="unit" sort={sort}>Unidade</SortHead><SortHead column="sector" sort={sort}>Setor</SortHead>
        <SortHead className="text-right" column="games" sort={sort}>Jogos</SortHead><SortHead className="text-right" column="stars" sort={sort}>Estrelas</SortHead><SortHead className="text-right" column="points" sort={sort}>Pontos</SortHead>
      </tr></thead>
      <tbody>
        {people.map(person => <tr className="border-t border-border transition-colors hover:bg-muted/60 [&>td]:px-4 [&>td]:py-2.5" key={person.id}>
          <td><Place position={person.position} /></td>
          <td className="font-semibold" data-no-translate>{person.name}</td>
          <td className="text-muted-foreground" data-no-translate>{person.unit ?? '—'}</td>
          <td className="text-muted-foreground" data-no-translate>{person.sector ?? '—'}</td>
          <td className="text-right tabular-nums">{person.games}</td>
          <td className="text-right tabular-nums">{person.stars}</td>
          <td className="text-right font-semibold tabular-nums">{whole(person.points)}</td>
        </tr>)}
      </tbody>
    </table>
    </Panel>
  );
}
