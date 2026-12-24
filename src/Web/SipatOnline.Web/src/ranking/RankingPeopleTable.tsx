import type { CompanyRanking } from '@/api';
import { cn } from '@/lib/utils';
import { Panel, Place } from './RankingParts';
import { whole } from '@/lib/format';

export default function RankingPeopleTable({ people, loading }: { people: CompanyRanking['people']; loading: boolean }) {
  return (
    <Panel className={cn('transition-opacity', loading && 'opacity-60')}>
    <table className="m-0 w-full min-w-[40rem] border-collapse text-sm">
      <thead><tr className="text-left text-[0.6875rem] font-semibold tracking-[0.06em] text-muted-foreground uppercase [&>th]:px-4 [&>th]:py-2.5">
        <th scope="col">Posição</th><th scope="col">Colaborador</th><th scope="col">Unidade</th><th scope="col">Setor</th>
        <th className="text-right" scope="col">Jogos</th><th className="text-right" scope="col">Estrelas</th><th className="text-right" scope="col">Pontos</th>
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
